using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using System;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.UnityEngine.Extensions;
using SDG.Unturned;
using UnityEngine;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("baseinfo")]
    [CommandDescription("Shows information about nearby base")]
    public class CommandBaseInfo : UnturnedCommand
    {
        private readonly UEssentialsConfiguration m_Configuration;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandBaseInfo(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = (UEssentialsConfiguration)serviceProvider.GetService(typeof(UEssentialsConfiguration))!;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            var pos = unturnedPlayer.Transform.Position.ToUnityVector();
            var radius = m_Configuration.Base.InfoRadius;

            int structureCount = 0;
            int barricadeCount = 0;
            float totalHealth = 0;
            float maxHealth = 0;

            await UniTask.SwitchToMainThread();

            // Search for structures
            for (byte x = 0; x < Regions.WORLD_SIZE; x++)
            {
                for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                {
                    var region = StructureManager.regions[x, y];
                    foreach (var drop in region.drops)
                    {
                        if (Vector3.Distance(drop.model.position, pos) <= radius)
                        {
                            var data = drop.GetServersideData();
                            structureCount++;
                            totalHealth += data.structure.health;
                            maxHealth += drop.asset.health;
                        }
                    }
                }
            }

            // Search for barricades
            for (byte x = 0; x < Regions.WORLD_SIZE; x++)
            {
                for (byte y = 0; y < Regions.WORLD_SIZE; y++)
                {
                    var region = BarricadeManager.regions[x, y];
                    foreach (var drop in region.drops)
                    {
                        if (Vector3.Distance(drop.model.position, pos) <= radius)
                        {
                            var data = drop.GetServersideData();
                            barricadeCount++;
                            totalHealth += data.barricade.health;
                            maxHealth += drop.asset.health;
                        }
                    }
                }
            }

            await UniTask.SwitchToThreadPool();

            if (structureCount == 0 && barricadeCount == 0)
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["baseinfo:not_found"]);
                return;
            }

            float healthPercent = maxHealth > 0 ? (totalHealth / maxHealth) * 100 : 0;

            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["baseinfo:header", new { Radius = radius }]);
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["baseinfo:structures", new { Count = structureCount }]);
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["baseinfo:barricades", new { Count = barricadeCount }]);
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["baseinfo:health", new { Percent = healthPercent, Current = totalHealth, Max = maxHealth }]);
        }
    }
}
