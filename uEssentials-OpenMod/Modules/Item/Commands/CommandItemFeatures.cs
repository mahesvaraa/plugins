#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using UEssentialsOpenMod;
using OpenMod.Core.Permissions;

using UEssentialsOpenMod.Modules.Item.Components;

namespace UEssentialsOpenMod.Modules.Item.Commands
{
    [Command("itemfeatures")]
    [CommandAlias("if")]
    [CommandDescription("Toggle item features like auto-reload and auto-repair.")]
    [RegisterCommandPermission("uessentials.itemfeatures")]
    public class CommandItemFeatures : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandItemFeatures(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config == null || !config.ItemFeatures.Enabled)
            {
                await user.PrintHintAsync(m_StringLocalizer["FEATURE_DISABLED"]);
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            var feature = Context.Parameters[0].ToLowerInvariant();
            var component = user.Player.Player.gameObject.GetComponent<ItemFeaturesComponent>();
            if (component == null)
            {
                component = user.Player.Player.gameObject.AddComponent<ItemFeaturesComponent>();
                component.Initialize(user.Player, config);
            }

            if (feature == "reload")
            {
                component.AutoReload = !component.AutoReload;
                var statusKey = component.AutoReload ? "AUTO_RELOAD_ENABLED" : "AUTO_RELOAD_DISABLED";
                await user.PrintHintAsync(m_StringLocalizer[statusKey]);
            }
            else if (feature == "repair")
            {
                component.AutoRepair = !component.AutoRepair;
                var statusKey = component.AutoRepair ? "AUTO_REPAIR_ENABLED" : "AUTO_REPAIR_DISABLED";
                await user.PrintHintAsync(m_StringLocalizer[statusKey]);
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }
        }
    }
}

