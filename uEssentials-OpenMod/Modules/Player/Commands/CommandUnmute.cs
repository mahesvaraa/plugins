using UEssentialsOpenMod.Extensions;
using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Users;
using UEssentialsOpenMod.Services;
using OpenMod.Core.Permissions;
using OpenMod.API.Users;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("unmute")]
    [CommandDescription("Unmutes a player.")]
    [CommandSyntax("<player>")]
    [RegisterCommandPermission("uessentials.unmute")]
    public class CommandUnmute : UnturnedCommand
    {
        private readonly IMuteService m_MuteService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUserManager m_UserManager;

        public CommandUnmute(
            IMuteService muteService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUserManager userManager,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_MuteService = muteService;
            m_StringLocalizer = stringLocalizer;
            m_UserManager = userManager;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            string targetName = Context.Parameters[0];
            var target = await m_UserManager.FindUserAsync(KnownActorTypes.Player, targetName, UserSearchMode.FindByNameOrId);

            if (target == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                return;
            }

            await m_MuteService.UnmuteAsync(target.Id);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["UNMUTE_SUCCESS", target.DisplayName]);
            
            if (target is UnturnedUser targetUser)
            {
                await targetUser.PrintHintAsync(m_StringLocalizer["UNMUTE_NOTIFICATION"]);
            }
        }
    }
}
