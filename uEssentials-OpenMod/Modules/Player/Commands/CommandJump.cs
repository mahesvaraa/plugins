#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using UnityEngine;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("jump")]
    [CommandDescription("Teleports you to a position you are looking towards.")]
    [RegisterCommandPermission("uessentials.jump")]
    public class CommandJump : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandJump(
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

            await CheckPermissionAsync("uessentials.jump");

            float maxDistance = 1000f;

            if (Context.Parameters.Count == 1)
            {
                if (!float.TryParse(Context.Parameters[0], out maxDistance))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[0]]);
                    return;
                }
            }
            else if (Context.Parameters.Count > 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            await UniTask.SwitchToMainThread();

            var look = user.Player.Player.look;
            var ray = new Ray(look.aim.position, look.aim.forward);
            
            // Using a broader mask to hit objects and ground correctly
            int mask = SDG.Unturned.RayMasks.BARRICADE | SDG.Unturned.RayMasks.STRUCTURE | SDG.Unturned.RayMasks.LARGE | SDG.Unturned.RayMasks.MEDIUM | SDG.Unturned.RayMasks.SMALL | SDG.Unturned.RayMasks.GROUND | SDG.Unturned.RayMasks.ENVIRONMENT;
            
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, mask))
            {
                var point = hit.point;
                // Add a small offset based on the normal to avoid getting stuck in surfaces
                point += hit.normal * 1.5f; 

                // Save previous position for /back
                UEssentialsOpenMod.Commands.CommandBack.SetPreviousPosition(user.SteamId.m_SteamID, user.Player.Player.transform.position);

                user.Player.Player.teleportToLocationUnsafe(point, user.Player.Player.transform.rotation.eulerAngles.y);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["JUMPED", Math.Round(point.x, 2), Math.Round(point.y, 2), Math.Round(point.z, 2)]);
            }
            else
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["JUMP_NO_POSITION"]);
            }
        }
    }
}


