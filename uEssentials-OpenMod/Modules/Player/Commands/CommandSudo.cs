#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using System.Linq;
using OpenMod.API.Users;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("sudo")]
    [CommandDescription("Execute a command as another player.")]
    [CommandSyntax("<player> <command> [args]")]
    [RegisterCommandPermission("uessentials.sudo")]
    public class CommandSudo : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly ICommandExecutor m_CommandExecutor;

        public CommandSudo(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            ICommandExecutor commandExecutor,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_CommandExecutor = commandExecutor;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.sudo");

            if (Context.Parameters.Count < 2)
            {
                throw new CommandWrongUsageException(Context);
            }

            string targetName = Context.Parameters[0];
            UnturnedUser? targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;

            if (targetUser == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                return;
            }

            string commandLine = string.Join(" ", Context.Parameters.ToList().Skip(1));
            if (commandLine.StartsWith("/"))
            {
                commandLine = commandLine.Substring(1);
            }

            string[] parts = commandLine.Split(' ');
            string command = parts[0];
            string[] args = parts.Skip(1).ToArray();

            await m_CommandExecutor.ExecuteAsync(targetUser, args, command);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["SUDO_EXECUTED", targetUser.DisplayName, command + " " + string.Join(" ", args)]);
        }
    }
}
