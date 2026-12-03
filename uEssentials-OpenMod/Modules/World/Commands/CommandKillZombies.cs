#nullable enable
using UEssentialsOpenMod.Extensions;
using System.Linq;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using Microsoft.Extensions.Localization;
using OpenMod.UnityEngine.Extensions;
using UnityEngine;

using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.World.Commands
{
    [Command("killzombies")]
    [CommandAlias("kz")]
    [CommandDescription("Kills all zombies on the map.")]
    [RegisterCommandPermission("uessentials.killzombies")]
    public class CommandKillZombies : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandKillZombies(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.killzombies");
            await UniTask.SwitchToMainThread();

            var killedCount = 0;
            Vector3 actorPosition = Vector3.zero;
            
            if (Context.Actor is UnturnedUser user)
            {
                actorPosition = user.Player.Transform.Position.ToUnityVector();
            }

            foreach (var region in ZombieManager.regions)
            {
                for (int i = region.zombies.Count - 1; i >= 0; i--)
                {
                    var zombie = region.zombies[i];
                    if (!zombie.isDead)
                    {
                        ZombieManager.sendZombieDead(zombie, actorPosition);
                        killedCount++;
                    }
                }
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["KILLED_ZOMBIES", killedCount]);
        }
    }
}

