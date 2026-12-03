#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;
using System;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("vanish")]
    [CommandDescription("Toggles vanish mode for yourself or another player.")]
    [RegisterCommandPermission("uessentials.vanish")]
    [RegisterCommandPermission("uessentials.vanish.other")]
    public class CommandVanish : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IGodVanishService m_GodVanishService;

        public CommandVanish(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IGodVanishService godVanishService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_GodVanishService = godVanishService;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser? targetUser;

            if (Context.Parameters.Count == 0)
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await CheckPermissionAsync("uessentials.vanish");
                targetUser = user;
            }
            else
            {
                await CheckPermissionAsync("uessentials.vanish.other");
                var targetName = Context.Parameters[0];
                targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;

                if (targetUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                    return;
                }
            }

            var steamId = targetUser.SteamId.m_SteamID.ToString();
            bool isVanish = m_GodVanishService.ToggleVanishMode(steamId);

            await UniTask.SwitchToMainThread();
            
            var zombieIgnore = targetUser.Player.Player.GetComponent<UEssentialsOpenMod.Components.ZombieIgnoreComponent>();
            if (zombieIgnore == null)
            {
                zombieIgnore = targetUser.Player.Player.gameObject.AddComponent<UEssentialsOpenMod.Components.ZombieIgnoreComponent>();
            }
            zombieIgnore.IgnoreZombies = isVanish;
            
            if (isVanish)
            {
                await Context.Actor.PrintHintAsync(targetUser == Context.Actor 
                    ? m_StringLocalizer["VANISH_ENABLED"] 
                    : m_StringLocalizer["VANISH_ENABLED_OTHER", targetUser.DisplayName]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(targetUser == Context.Actor 
                    ? m_StringLocalizer["VANISH_DISABLED"] 
                    : m_StringLocalizer["VANISH_DISABLED_OTHER", targetUser.DisplayName]);
            }
        }
    }
}



