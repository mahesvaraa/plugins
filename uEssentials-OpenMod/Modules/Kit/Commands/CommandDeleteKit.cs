#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Modules.Kit.Services;

namespace UEssentialsOpenMod.Modules.Kit.Commands
{
    [Command("deletekit")]
    [CommandDescription("Deletes an existing kit.")]
    [RegisterCommandPermission("uessentials.deletekit")]
    public class CommandDeleteKit : UnturnedCommand
    {
        private readonly IKitManager m_KitManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandDeleteKit(
            IKitManager kitManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_KitManager = kitManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.deletekit");

            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            var kitName = Context.Parameters[0];

            if (!m_KitManager.Contains(kitName))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_NOT_EXIST", kitName]);
                return;
            }

            m_KitManager.Delete(kitName);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["DELETED_KIT", kitName]);
        }
    }
}



