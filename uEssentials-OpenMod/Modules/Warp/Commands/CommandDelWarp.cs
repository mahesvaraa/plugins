#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using System;
using UEssentialsOpenMod.Modules.Warp.Services;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Warp.Commands
{
    [Command("delwarp")]
    [CommandAlias("dw")]
    [CommandDescription("Delete a warp.")]
    [RegisterCommandPermission("uessentials.delwarp")]
    public class CommandDelWarp : UnturnedCommand
    {
        private readonly IWarpManager m_WarpManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandDelWarp(
            IWarpManager warpManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_WarpManager = warpManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.delwarp");

            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            var warpName = Context.Parameters[0];

            if (!m_WarpManager.Contains(warpName))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_NOT_FOUND", warpName]);
                return;
            }

            if (m_WarpManager.Delete(warpName))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_DELETED", warpName]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_NOT_FOUND", warpName]);
            }
        }
    }
}



