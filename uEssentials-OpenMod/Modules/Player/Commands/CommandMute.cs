using UEssentialsOpenMod.Extensions;
using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using UEssentialsOpenMod.Services;
using OpenMod.Core.Permissions;
using OpenMod.Core.Console;
using OpenMod.API.Users;
using OpenMod.Core.Users;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("mute")]
    [CommandDescription("Mutes a player from text chat.")]
    [CommandSyntax("<player> [duration] [reason]")]
    [RegisterCommandPermission("uessentials.mute")]
    public class CommandMute : UnturnedCommand
    {
        private readonly IMuteService m_MuteService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUserManager m_UserManager;

        public CommandMute(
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
            var target = await m_UserManager.FindUserAsync(OpenMod.Core.Users.KnownActorTypes.Player, targetName, OpenMod.API.Users.UserSearchMode.FindByNameOrId);

            if (target == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                return;
            }

            TimeSpan? duration = null;
            string reason = "No reason";

            if (Context.Parameters.Count >= 2)
            {
                if (TryParseTimeSpan(Context.Parameters[1], out var parsedDuration))
                {
                    duration = parsedDuration;
                    if (Context.Parameters.Count >= 3)
                    {
                        reason = string.Join(" ", Context.Parameters.Skip(2));
                    }
                }
                else
                {
                    reason = string.Join(" ", Context.Parameters.Skip(1));
                }
            }

            await m_MuteService.MuteAsync(target.Id, duration, reason);

            string durationStr = duration.HasValue ? duration.Value.ToString(@"dd\.hh\:mm\:ss") : "Permanent";
            await Context.Actor.PrintHintAsync(m_StringLocalizer["MUTE_SUCCESS", target.DisplayName, durationStr, reason]);
            
            if (target is UnturnedUser targetUser)
            {
                await targetUser.PrintHintAsync(m_StringLocalizer["MUTE_NOTIFICATION", durationStr, reason]);
            }
        }

        private bool TryParseTimeSpan(string input, out TimeSpan result)
        {
            result = TimeSpan.Zero;
            if (string.IsNullOrEmpty(input)) return false;

            char unit = input[input.Length - 1];
            if (!double.TryParse(input.Substring(0, input.Length - 1), out double value)) return false;

            switch (char.ToLower(unit))
            {
                case 's': result = TimeSpan.FromSeconds(value); return true;
                case 'm': result = TimeSpan.FromMinutes(value); return true;
                case 'h': result = TimeSpan.FromHours(value); return true;
                case 'd': result = TimeSpan.FromDays(value); return true;
                default: return false;
            }
        }
    }
}
