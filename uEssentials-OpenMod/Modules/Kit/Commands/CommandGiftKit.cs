#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.API.Permissions;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Permissions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using OpenMod.Extensions.Economy.Abstractions;
using Microsoft.Extensions.Logging;
using UEssentialsOpenMod.Extensions;
using UEssentialsOpenMod.Modules.Kit.Services;

namespace UEssentialsOpenMod.Commands
{
    [Command("giftkit")]
    [CommandDescription("Gifts a kit to another player.")]
    [CommandSyntax("<player> <kit>")]
    [RegisterCommandPermission("uessentials.giftkit")]
    public class CommandGiftKit : UnturnedCommand
    {
        private readonly IKitManager m_KitManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IEconomyProvider? m_EconomyProvider;
        private readonly IConfiguration m_Configuration;
        private readonly ILogger<CommandGiftKit> m_Logger;

        public CommandGiftKit(
            IKitManager kitManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IEnumerable<IEconomyProvider> economyProviders,
            IConfiguration configuration,
            ILogger<CommandGiftKit> logger,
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
            await CheckPermissionAsync("uessentials.giftkit");

            if (Context.Parameters.Count != 2)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (Context.Actor is not UnturnedUser sender)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            var targetPlayer = await Context.Parameters.GetAsync<UnturnedUser>(0);
            var kitName = Context.Parameters[1];

            if (!m_KitManager.Contains(kitName))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NOT_EXIST", kitName]);
                return;
            }

            var kit = m_KitManager.GetByName(kitName)!;

            // Check sender permissions for the kit
            string kitPermission = string.IsNullOrEmpty(kit.Permission) ? $"uessentials.kit.{kit.Name}" : kit.Permission;
            var hasPermission = await PermissionExtensions.HasPermissionAsync(sender, kitPermission);
            if (!hasPermission)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NO_PERMISSION", kitName]);
                return;
            }

            var now = DateTime.Now;
            var expiry = m_KitManager.GetCooldown(sender.SteamId.m_SteamID, kit.Name);
            
            if (expiry > now)
            {
                var remainingCooldown = expiry - now;
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_COOLDOWN", remainingCooldown.ToString(@"hh\:mm\:ss")]);
                return;
            }

            // Check global cooldown for sender
            var ueConfig = m_Configuration.Get<UEssentialsConfiguration>();
            var globalCooldown = ueConfig?.Kit.GlobalCooldown ?? 0;

            if (globalCooldown > 0)
            {
                var globalExpiry = m_KitManager.GetCooldown(sender.SteamId.m_SteamID, "global");
                if (globalExpiry > now)
                {
                    var remainingCooldown = globalExpiry - now;
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_COOLDOWN", remainingCooldown.ToString(@"hh\:mm\:ss")]);
                    return;
                }
            }

            // Check economy for sender
            if (kit.Cost > 0)
            {
                if (m_EconomyProvider == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["ECONOMY_NOT_AVAILABLE"]);
                    return;
                }

                var balance = await m_EconomyProvider.GetBalanceAsync(sender.Id, sender.Type);
                if (balance < kit.Cost)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NO_MONEY", kit.Cost, ""]);
                    return;
                }

                await m_EconomyProvider.UpdateBalanceAsync(sender.Id, sender.Type, -kit.Cost, "Kit Gift");
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_PAID", kit.Cost, ""]);
            }

            await UniTask.SwitchToMainThread();

            // Give items to target
            int givenItems = 0;
            foreach (var item in kit.Items)
            {
                if (item == null) continue;
                try
                {
                    await item.GiveItem(targetPlayer);
                    givenItems++;
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, $"Failed to gift kit item to {targetPlayer.DisplayName}");
                }
            }

            // Set cooldown on sender
            if (kit.Cooldown > 0)
            {
                m_KitManager.SetCooldown(sender.SteamId.m_SteamID, kit.Name, DateTime.Now.AddSeconds(kit.Cooldown));
            }

            if (globalCooldown > 0)
            {
                m_KitManager.SetCooldown(sender.SteamId.m_SteamID, "global", DateTime.Now.AddSeconds(globalCooldown));
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_GIVEN_SENDER", kitName, targetPlayer.DisplayName]);
            await targetPlayer.PrintHintAsync(m_StringLocalizer["KIT_GIVEN_RECEIVER", kitName]);
        }
    }
}
