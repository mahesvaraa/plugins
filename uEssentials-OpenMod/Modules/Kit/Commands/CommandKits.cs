#nullable enable
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Eventing;
using OpenMod.API.Plugins;
using OpenMod.Core.Configuration;
using OpenMod.API.Ioc;
using OpenMod.API.Localization;
using OpenMod.API.Permissions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UniTask = Cysharp.Threading.Tasks.UniTask;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Extensions;
using UEssentialsOpenMod.Modules.Kit.Services;
using KitModel = UEssentialsOpenMod.Modules.Kit.Models.Kit;

namespace UEssentialsOpenMod.Modules.Kit.Commands
{
    [Command("kits")]
    [CommandAlias("klist")]
    [CommandDescription("Lists all available kits.")]
    [RegisterCommandPermission("uessentials.kits")]
    public class CommandKits : UnturnedCommand
    {
        private readonly IKitManager m_KitManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandKits(
            IKitManager kitManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_KitManager = kitManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.kits");

            var kits = new List<KitModel>();
            foreach (var kit in m_KitManager.Kits)
            {
                var hasPermission = string.IsNullOrEmpty(kit.Permission) 
                    ? await PermissionExtensions.HasPermissionAsync(Context.Actor, $"uessentials.kit.{kit.Name}")
                    : await PermissionExtensions.HasPermissionAsync(Context.Actor, kit.Permission);

                if (hasPermission)
                {
                    kits.Add(kit);
                }
            }

            if (kits.Count == 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NONE"]);
                return;
            }

            string kitsString = string.Join(", ", kits.Select(k => k.Name));
            await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_LIST", kitsString]);
        }
    }
}



