#nullable enable
using UEssentialsOpenMod.Extensions;
using System.Linq;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using OpenMod.Core.Permissions;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.World.Commands
{
    [Command("respawnzombies")]
    [CommandAlias("rzombies")]
    [CommandDescription("Respawn all zombies on the map.")]
    [RegisterCommandPermission("uessentials.respawnzombies")]
    public class CommandRespawnZombies : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandRespawnZombies(IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.respawnzombies");

            await UniTask.SwitchToMainThread();

            int count = ZombieManager.regions.Sum(r => r.zombies.Count);
            
            for (byte i = 0; i < ZombieManager.regions.Length; i++)
            {
                foreach (var zombie in ZombieManager.regions[i].zombies.ToList())
                {
                    if (zombie != null)
                    {
                        ZombieManager.sendZombieDead(zombie, Vector3.up);
                    }
                }
                ZombieManager.instance.generateZombies(i);
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["RESPAWNED_ZOMBIES", count]);
        }
    }
}

