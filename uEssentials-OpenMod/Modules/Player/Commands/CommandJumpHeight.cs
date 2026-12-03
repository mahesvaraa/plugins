#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("jumpheight")]
    [CommandAlias("jump")]
    [CommandDescription("Changes your jump height multiplier")]
    [RegisterCommandPermission("uessentials.jumpheight")]
    public class CommandJumpHeight : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandJumpHeight(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = Context.Actor as UnturnedUser;
            if (user == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            await CheckPermissionAsync("uessentials.jumpheight");

            if (!float.TryParse(Context.Parameters[0], out float jumpMultiplier))
            {
                await user.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[0]]);
                return;
            }

            await UniTask.SwitchToMainThread();

            user.Player.Player.movement.pluginJumpMultiplier = jumpMultiplier;

            await user.PrintHintAsync(m_StringLocalizer["JUMP_CHANGED", jumpMultiplier.ToString()]);
        }
    }
}
