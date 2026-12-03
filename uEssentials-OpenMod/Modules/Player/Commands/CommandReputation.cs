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
using System.Linq;
using System.Collections.Generic;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("reputation")]
    [CommandAlias("rep")]
    [CommandDescription("Give reputation to you/player")]
    [CommandSyntax("<amount> [target/*]")]
    [RegisterCommandPermission("uessentials.reputation")]
    [RegisterCommandPermission("uessentials.reputation.other")]
    [RegisterCommandPermission("uessentials.reputation.all")]
    public class CommandReputation : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private const int MAX_INPUT_VALUE = 10000000;

        public CommandReputation(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!int.TryParse(Context.Parameters[0], out int amount))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[0]]);
                return;
            }

            if (amount > MAX_INPUT_VALUE || amount < -MAX_INPUT_VALUE)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["NUMBER_BETWEEN", -MAX_INPUT_VALUE, MAX_INPUT_VALUE]);
                return;
            }

            UnturnedUser? target = null;
            bool isEveryone = false;

            if (Context.Parameters.Count >= 2)
            {
                var targetStr = Context.Parameters[1];
                if (targetStr.Equals("*", StringComparison.OrdinalIgnoreCase) || targetStr.Equals("all", StringComparison.OrdinalIgnoreCase))
                {
                    await CheckPermissionAsync("uessentials.reputation.all");
                    isEveryone = true;
                }
                else
                {
                    await CheckPermissionAsync("uessentials.reputation.other");
                    target = m_UnturnedUserDirectory.FindUser(targetStr, UserSearchMode.FindByNameOrId) as UnturnedUser;
                    if (target == null)
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetStr]);
                        return;
                    }
                }
            }
            else
            {
                if (Context.Actor is not UnturnedUser self)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }
                await CheckPermissionAsync("uessentials.reputation");
                target = self;
            }

            List<UnturnedUser>? everyone = null;
            if (isEveryone)
            {
                everyone = m_UnturnedUserDirectory.GetOnlineUsers().OfType<UnturnedUser>().ToList();
            }

            await UniTask.SwitchToMainThread();
            if (isEveryone && everyone != null)
            {
                foreach (var user in everyone)
                {
                    if (user is UnturnedUser uUser)
                    {
                        GiveRep(uUser, amount);
                    }
                }

                string msgKey = amount >= 0 ? "REPUTATION_GIVEN_EVERYONE" : "REPUTATION_TAKE_EVERYONE";
                await Context.Actor.PrintHintAsync(m_StringLocalizer[msgKey, Math.Abs(amount)]);
            }
            else if (target != null)
            {
                GiveRep(target, amount);
                
                string msgKey = amount >= 0 ? "REPUTATION_GIVEN" : "REPUTATION_TAKE";
                await Context.Actor.PrintHintAsync(m_StringLocalizer[msgKey, Math.Abs(amount), target.DisplayName]);
            }
        }

        private void GiveRep(UnturnedUser user, int amount)
        {
            user.Player.Player.skills.askRep(amount);
            string msgKey = amount >= 0 ? "REPUTATION_RECEIVED" : "REPUTATION_LOST";
            user.PrintHintAsync(m_StringLocalizer[msgKey, Math.Abs(amount)]).Forget();
        }
    }
}



