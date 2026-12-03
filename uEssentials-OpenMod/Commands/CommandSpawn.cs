#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using Cysharp.Threading.Tasks;

using OpenMod.Unturned.Players;
using OpenMod.UnityEngine.Extensions;
using SDG.Unturned;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using UnityEngine;

namespace UEssentialsOpenMod.Commands
{
    [Command("spawn")]
    [CommandDescription("Teleports you to the spawn point.")]
    [RegisterCommandPermission("uessentials.spawn")]
    public class CommandSpawn : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandSpawn(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.spawn");

            await UniTask.SwitchToMainThread();
            var player = user.Player;

            if (player.Player.stance.stance == SDG.Unturned.EPlayerStance.DRIVING ||
                player.Player.stance.stance == SDG.Unturned.EPlayerStance.SITTING)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CANNOT_TELEPORT_DRIVING"]);
                return;
            }

            // В OpenMod нет прямого метода для спавна, получаем точку спавна из LevelPlayers
            var spawnPoint = LevelPlayers.getSpawn(false);
            UEssentialsOpenMod.Commands.CommandBack.SetPreviousPosition(user.SteamId.m_SteamID, player.Transform.Position.ToUnityVector());
            player.Player.teleportToLocationUnsafe(spawnPoint.point, spawnPoint.angle);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["SPAWN_SUCCESS"]);
        }
    }
}


