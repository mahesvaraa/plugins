#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using UEssentialsOpenMod.Modules.Kit.Services;
using UEssentialsOpenMod.Modules.Kit.Models;
using SDG.Unturned;
using UnityEngine;

using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Kit.Commands
{
    [Command("dropkit")]
    [CommandDescription("Drops a kit at your current location.")]
    [RegisterCommandPermission("uessentials.dropkit")]
    public class CommandDropKit : UnturnedCommand
    {
        private readonly IKitManager m_KitManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandDropKit(
            IKitManager kitManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_KitManager = kitManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.dropkit");

            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (Context.Actor is not UnturnedUser player)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            var kitName = Context.Parameters[0];

            var kit = m_KitManager.GetByName(kitName);
            if (kit == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NOT_EXIST", kitName]);
                return;
            }

            await UniTask.SwitchToMainThread();

            foreach (var item in kit.Items)
            {
                await item.DropItem(player, player.Player.Player.transform.position);
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["DROPKIT_SENDER", kitName]);
        }
    }
}



