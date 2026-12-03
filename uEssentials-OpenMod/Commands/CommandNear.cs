using UEssentialsOpenMod.Extensions;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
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
    [Command("near")]
    [CommandDescription("Shows nearest locations")]
    public class CommandNear : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandNear(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }
            
            await UniTask.SwitchToMainThread();
            var pos = unturnedPlayer.Transform.Position.ToUnityVector();

            var locations = LevelNodes.nodes
                .OfType<LocationNode>()
                .Select(node => new
                {
                    Name = node.name,
                    Distance = Vector3.Distance(node.point, pos)
                })
                .OrderBy(loc => loc.Distance)
                .Take(5)
                .ToList();
            await UniTask.SwitchToThreadPool();

            if (locations.Count == 0)
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["near:not_found"]);
                return;
            }

            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["near:header"]);
            foreach (var loc in locations)
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["near:entry", new { Name = loc.Name, Distance = loc.Distance }]);
            }
        }
    }
}
