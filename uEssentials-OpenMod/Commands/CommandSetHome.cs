#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.Unturned.Commands;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using Cysharp.Threading.Tasks;

using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using UnityEngine;
using Microsoft.Extensions.Localization;

namespace UEssentialsOpenMod.Commands
{
    [Command("sethome")]
    [CommandDescription("Sets your home point for teleportation.")]
    [RegisterCommandPermission("uessentials.home")]
    public class CommandSetHome : UnturnedCommand
    {
        private readonly IHomeStorage m_HomeStorage;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandSetHome(
            IHomeStorage homeStorage,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_HomeStorage = homeStorage;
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

            await CheckPermissionAsync("uessentials.home");

            await m_HomeStorage.LoadAsync();

            await UniTask.SwitchToMainThread();
            var player = unturnedPlayer.Player;

            if (player.stance.stance == SDG.Unturned.EPlayerStance.DRIVING ||
                player.stance.stance == SDG.Unturned.EPlayerStance.SITTING)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CANNOT_TELEPORT_DRIVING"]);
                return;
            }

            var position = player.transform.position;
            m_HomeStorage.SetHome(unturnedPlayer.SteamId.m_SteamID, position);
            await m_HomeStorage.SaveAsync();
            await Context.Actor.PrintHintAsync(m_StringLocalizer["HOME_SET"]);
        }
    }
}


