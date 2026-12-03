#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using SDG.Unturned;
using System;

using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("experience")]
    [CommandAlias("xp")]
    [CommandDescription("Give experience to a player.")]
    [RegisterCommandPermission("uessentials.experience")]
    [RegisterCommandPermission("uessentials.experience.other")]
    public class CommandExperience : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandExperience(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            UnturnedUser? target;
            uint amount;

            if (Context.Parameters.Count == 1)
            {
                await CheckPermissionAsync("uessentials.experience");
                if (Context.Actor is not UnturnedUser self)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                if (!uint.TryParse(Context.Parameters[0], out amount))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[0]]);
                    return;
                }
                target = self;
            }
            else
            {
                await CheckPermissionAsync("uessentials.experience.other");
                target = m_UnturnedUserDirectory.FindUser(Context.Parameters[0], UserSearchMode.FindByNameOrId) as UnturnedUser;
                if (target == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", Context.Parameters[0]]);
                    return;
                }

                if (!uint.TryParse(Context.Parameters[1], out amount))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[1]]);
                    return;
                }
            }

            await UniTask.SwitchToMainThread();
            target.Player.Player.skills.ServerSetExperience(target.Player.Player.skills.experience + amount);

            if (target == Context.Actor)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["EXPERIENCE_GIVEN_SELF", amount]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["EXPERIENCE_GIVEN", amount, target.DisplayName]);
                await target.PrintHintAsync(m_StringLocalizer["EXPERIENCE_GIVEN_SELF", amount]);
            }
        }
    }
}



