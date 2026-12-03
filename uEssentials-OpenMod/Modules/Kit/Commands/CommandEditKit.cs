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
using KitModel = UEssentialsOpenMod.Modules.Kit.Models.Kit;

using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Kit.Commands
{
    [Command("editkit")]
    [CommandDescription("Edits an existing kit.")]
    [RegisterCommandPermission("uessentials.editkit")]
    public class CommandEditKit : UnturnedCommand
    {
        private readonly IKitManager m_KitManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandEditKit(
            IKitManager kitManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_KitManager = kitManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.editkit");

            if (Context.Parameters.Count < 3)
            {
                throw new CommandWrongUsageException(Context);
            }

            var kitName = Context.Parameters[0];
            var property = Context.Parameters[1].ToLowerInvariant();
            var value = Context.Parameters[2];

            var kit = m_KitManager.GetByName(kitName);
            if (kit == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NOT_EXIST", kitName]);
                return;
            }

            switch (property)
            {
                case "cooldown":
                    if (!uint.TryParse(value, out uint cooldown))
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", value]);
                        return;
                    }
                    kit.Cooldown = cooldown;
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_PROPERTY_UPDATED", property, kitName, cooldown]);
                    break;

                case "cost":
                    if (!decimal.TryParse(value, out decimal cost))
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", value]);
                        return;
                    }
                    kit.Cost = cost;
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_PROPERTY_UPDATED", property, kitName, cost]);
                    break;

                case "resetcooldownwhendie":
                    if (!bool.TryParse(value, out bool resetCooldownWhenDie))
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_BOOLEAN", value]);
                        return;
                    }
                    kit.ResetCooldownWhenDie = resetCooldownWhenDie;
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_PROPERTY_UPDATED", property, kitName, resetCooldownWhenDie]);
                    break;

                default:
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_PROPERTY_UNKNOWN", property]);
                    throw new CommandWrongUsageException(Context);
            }

            await m_KitManager.SaveAsync();
        }
    }
}



