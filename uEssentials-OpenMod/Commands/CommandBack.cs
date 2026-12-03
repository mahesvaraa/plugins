#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.API.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using Cysharp.Threading.Tasks;

using OpenMod.Unturned.Players;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using UnityEngine;
using OpenMod.UnityEngine.Extensions;

namespace UEssentialsOpenMod.Commands
{
    [Command("back")]
    [CommandDescription("Returns you to your previous position after teleportation.")]
    [RegisterCommandPermission("uessentials.back")]
    public class CommandBack : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        // Хранилище предыдущих позиций игроков
        private static readonly ConcurrentDictionary<ulong, Vector3> _previousPositions = new ConcurrentDictionary<ulong, Vector3>();

        public CommandBack(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        // Метод для сохранения предыдущей позиции (вызывать из других команд при телепортации)
        public static void SetPreviousPosition(ulong steamId, Vector3 position)
        {
            _previousPositions[steamId] = position;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.back");

            if (!_previousPositions.TryGetValue(user.SteamId.m_SteamID, out var prevPos))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["BACK_NO_PREVIOUS"]);
                return;
            }

            var player = user.Player;
            await UniTask.SwitchToMainThread();
            player.Player.teleportToLocationUnsafe(prevPos, player.Player.transform.rotation.eulerAngles.y);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["BACK_SUCCESS"]);
            _previousPositions.TryRemove(user.SteamId.m_SteamID, out _);
        }
    }
}

