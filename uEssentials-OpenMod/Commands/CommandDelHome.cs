#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using OpenMod.Core.Commands;
using Cysharp.Threading.Tasks;
using System;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Commands
{
    [Command("delhome")]
    [CommandDescription("Deletes your home point.")]
    [RegisterCommandPermission("uessentials.home")]
    public class CommandDelHome : UnturnedCommand
    {
        private readonly IHomeStorage m_HomeStorage;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandDelHome(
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
            if (m_HomeStorage.GetHome(unturnedPlayer.SteamId.m_SteamID) == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["HOME_NOT_FOUND"]);
                return;
            }
            m_HomeStorage.DeleteHome(unturnedPlayer.SteamId.m_SteamID);
            await m_HomeStorage.SaveAsync();
            await Context.Actor.PrintHintAsync(m_StringLocalizer["HOME_DELETED"]);
        }
    }
}



