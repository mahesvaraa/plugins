using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Modules.Player.Components;
using UEssentialsOpenMod.Modules.Player.Services;
using UEssentialsOpenMod.Extensions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("jumpmode")]
    [CommandDescription("Toggles double jump or sets N-jump count.")]
    [RegisterCommandPermission("uessentials.jumpmode")]
    [CommandAlias("doublejump")]
    public class CommandJumpMode : UnturnedCommand
    {
        private readonly IJumpService m_JumpService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandJumpMode(
            IJumpService jumpService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_JumpService = jumpService;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            int count;
            if (Context.Parameters.Count > 0)
            {
                if (!Context.Parameters.TryGet<int>(0, out count) || count < 1)
                {
                    throw new CommandWrongUsageException(Context);
                }
            }
            else
            {
                // Toggle
                if (m_JumpService.IsJumpModeEnabled(user.SteamId))
                {
                    count = 1; // Disabled
                }
                else
                {
                    count = 2; // Enabled (double jump)
                }
            }

            await UniTask.SwitchToMainThread();
            m_JumpService.SetMaxJumps(user.SteamId, count);
            
            var player = user.Player.Player;
            var jumpComp = player.gameObject.GetComponent<JumpComponent>();
            if (jumpComp == null)
            {
                jumpComp = player.gameObject.AddComponent<JumpComponent>();
            }

            jumpComp.MaxJumps = count;
            jumpComp.ResetJumps();

            if (count > 1)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["JUMPMODE_ENABLED", count]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["JUMPMODE_DISABLED"]);
            }
        }
    }
}
