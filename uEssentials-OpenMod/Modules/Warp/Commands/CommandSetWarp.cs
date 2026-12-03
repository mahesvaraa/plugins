#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Eventing;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using UnityEngine;
using OpenMod.UnityEngine.Extensions;
using UEssentialsOpenMod.Modules.Warp.Models;
using UEssentialsOpenMod.Modules.Warp.Services;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Warp.Commands
{
    [Command("setwarp")]
    [CommandAlias("sw")]
    [CommandDescription("Set a warp.")]
    [RegisterCommandPermission("uessentials.setwarp")]
    public class CommandSetWarp : UnturnedCommand
    {
        private readonly IWarpManager m_WarpManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandSetWarp(
            IWarpManager warpManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_WarpManager = warpManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.setwarp");

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            var warpName = Context.Parameters[0];

            if (m_WarpManager.Contains(warpName))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_ALREADY_EXISTS", warpName]);
                return;
            }

            WarpData warp;
            if (Context.Parameters.Count == 1)
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                var player = user.Player;
                warp = new WarpData(warpName, player.Player.transform.position.ToSystemVector(), player.Player.transform.rotation.eulerAngles.y);
            }
            else if (Context.Parameters.Count == 4)
            {
                if (!float.TryParse(Context.Parameters[1], out var x) ||
                    !float.TryParse(Context.Parameters[2], out var y) ||
                    !float.TryParse(Context.Parameters[3], out var z))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_COORDS", Context.Parameters[1], Context.Parameters[2], Context.Parameters[3]]);
                    return;
                }
                warp = new WarpData(warpName, new System.Numerics.Vector3(x, y, z), 0.0f);
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }

            m_WarpManager.Add(warp);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["WARP_ADDED", warpName]);
        }
    }
}



