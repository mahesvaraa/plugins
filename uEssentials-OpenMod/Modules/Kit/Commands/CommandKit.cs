#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.API.Eventing;
using OpenMod.API.Permissions;
using OpenMod.API.Plugins;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using OpenMod.Core.Permissions;
using OpenMod.Extensions.Economy.Abstractions;
using Microsoft.Extensions.Logging;
using UEssentialsOpenMod.Extensions;
using UEssentialsOpenMod.Modules.Kit.Models;
using UEssentialsOpenMod.Modules.Kit.Services;
using KitModel = UEssentialsOpenMod.Modules.Kit.Models.Kit;

namespace UEssentialsOpenMod.Modules.Kit.Commands
{
    [Command("kit")]
    [CommandAlias("k")]
    [CommandDescription("Gives you a kit.")]
    [RegisterCommandPermission("uessentials.kit")]
    public class CommandKit : UnturnedCommand
    {
        private readonly IKitManager m_KitManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IEconomyProvider? m_EconomyProvider;
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<CommandKit> m_Logger;

        public CommandKit(
            IKitManager kitManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IEnumerable<IEconomyProvider> economyProviders,
            IConfiguration configuration,
            ILogger<CommandKit> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_KitManager = kitManager;
            m_StringLocalizer = stringLocalizer;
            m_EconomyProvider = economyProviders.FirstOrDefault();
            m_Configuration = configuration;
            m_Logger = logger;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.kit");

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

            if (!m_KitManager.Contains(kitName))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NOT_EXIST", kitName]);
                return;
            }

            var kit = m_KitManager.GetByName(kitName)!;

            // Check permissions
            if (!string.IsNullOrEmpty(kit.Permission))
            {
                var hasPermission = await PermissionExtensions.HasPermissionAsync(player, kit.Permission);
                if (!hasPermission)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NO_PERMISSION", kitName]);
                    return;
                }
            }
            else
            {
                var hasPermission = await PermissionExtensions.HasPermissionAsync(player, $"uessentials.kit.{kit.Name}");
                if (!hasPermission)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NO_PERMISSION", kitName]);
                    return;
                }
            }

            var now = DateTime.Now;
            var expiry = m_KitManager.GetCooldown(player.SteamId.m_SteamID, kit.Name);
            
            if (expiry > now)
            {
                var remainingCooldown = expiry - now;
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_COOLDOWN", remainingCooldown.ToString(@"hh\:mm\:ss")]);
                return;
            }

            // Check global cooldown
            var ueConfig = m_Configuration.Get<UEssentialsConfiguration>();
            var globalCooldown = ueConfig?.Kit.GlobalCooldown ?? 0;

            if (globalCooldown > 0)
            {
                var globalExpiry = m_KitManager.GetCooldown(player.SteamId.m_SteamID, "global");
                if (globalExpiry > now)
                {
                    var remainingCooldown = globalExpiry - now;
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_COOLDOWN", remainingCooldown.ToString(@"hh\:mm\:ss")]);
                    return;
                }
            }

            // Check economy
            if (kit.Cost > 0)
            {
                if (m_EconomyProvider == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["ECONOMY_NOT_AVAILABLE"]);
                    return;
                }

                var balance = await m_EconomyProvider.GetBalanceAsync(player.Id, player.Type);
                if (balance < kit.Cost)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NO_MONEY", kit.Cost, ""]);
                    return;
                }

                await m_EconomyProvider.UpdateBalanceAsync(player.Id, player.Type, -kit.Cost, "Kit Purchase");
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_PAID", kit.Cost, ""]);
            }

            await UniTask.SwitchToMainThread();

            // Give items
            int givenItems = 0;
            foreach (var item in kit.Items)
            {
                if (item == null) continue;
                try
                {
                    await item.GiveItem(player);
                    givenItems++;
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, $"Failed to give kit item to {player.DisplayName}");
                }
            }

            if (kit.Cooldown > 0)
            {
                m_KitManager.SetCooldown(player.SteamId.m_SteamID, kit.Name, DateTime.Now.AddSeconds(kit.Cooldown));
            }

            if (globalCooldown > 0)
            {
                m_KitManager.SetCooldown(player.SteamId.m_SteamID, "global", DateTime.Now.AddSeconds(globalCooldown));
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_GIVEN", kitName]);
        }
    }
}


