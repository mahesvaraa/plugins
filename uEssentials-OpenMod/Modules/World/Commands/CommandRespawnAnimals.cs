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
using OpenMod.Core.Permissions;
using UnityEngine;

namespace UEssentialsOpenMod.Modules.World.Commands
{
    [Command("respawnanimals")]
    [CommandAlias("ranimals")]
    [CommandDescription("Respawn all animals on the map.")]
    [RegisterCommandPermission("uessentials.respawnanimals")]
    public class CommandRespawnAnimals : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandRespawnAnimals(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.respawnanimals");

            await UniTask.SwitchToMainThread();

            int count = AnimalManager.animals.Count;
            AnimalManager.askClearAllAnimals();
            
            foreach (var pack in AnimalManager.packs)
            {
                if (pack == null) continue;

                var availableSpawns = pack.spawns.ToList();
                foreach (var animal in pack.animals)
                {
                    if (animal == null || availableSpawns.Count == 0) continue;

                    int spawnIndex = UnityEngine.Random.Range(0, availableSpawns.Count);
                    var spawn = availableSpawns[spawnIndex];
                    availableSpawns.RemoveAt(spawnIndex);

                    Vector3 pos = spawn.point;
                    pos.y += 0.1f;
                    animal.sendRevive(pos, UnityEngine.Random.Range(0f, 360f));
                }
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["RESPAWNED_ANIMALS", count]);
        }
    }
}

