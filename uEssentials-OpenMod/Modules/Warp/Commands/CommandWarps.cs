#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using System;
using System.Linq;
using UEssentialsOpenMod.Modules.Warp.Services;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Warp.Commands
{
    [Command("warps")]
    [CommandAlias("listwarps")]
    [CommandDescription("List all warps.")]
    [RegisterCommandPermission("uessentials.warps")]
    public class CommandWarps : UnturnedCommand
    {
        private readonly IWarpManager m_WarpManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandWarps(
            IWarpManager warpManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_WarpManager = warpManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.warps");

            var warps = m_WarpManager.Warps;

            if (warps.Count == 0)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WARPS_NONE"]);
                return;
            }

            var warpList = string.Join(", ", warps.Select(w => w.Name));
            await Context.Actor.PrintHintAsync(m_StringLocalizer["WARPS_LIST", warpList]);
        }
    }
}



