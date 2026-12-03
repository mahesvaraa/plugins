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
    [Command("heal")]
    [CommandAlias("h")]
    [CommandDescription("Heal yourself or another player.")]
    [RegisterCommandPermission("uessentials.heal")]
    [RegisterCommandPermission("uessentials.heal.other")]
    public class CommandHeal : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandHeal(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            UnturnedUser? target;

            if (Context.Parameters.Count == 0)
            {
                await CheckPermissionAsync("uessentials.heal");
                if (Context.Actor is not UnturnedUser self)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }
                target = self;
            }
            else
            {
                await CheckPermissionAsync("uessentials.heal.other");
                target = m_UnturnedUserDirectory.FindUser(Context.Parameters[0], UserSearchMode.FindByNameOrId) as UnturnedUser;
                if (target == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", Context.Parameters[0]]);
                    return;
                }
            }

            await UniTask.SwitchToMainThread();
            var player = target.Player.Player;
            player.life.askHeal(100, true, true);
            player.life.serverModifyFood(100);
            player.life.serverModifyWater(100);
            player.life.serverModifyVirus(100);
            player.life.serverSetBleeding(false);
            player.life.serverSetLegsBroken(false);

            if (target == Context.Actor)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["HEAL_SUCCESS"]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["HEAL_SUCCESS_OTHER", target.DisplayName]);
                await target.PrintHintAsync(m_StringLocalizer["HEAL_SUCCESS"]);
            }
        }
    }
}



