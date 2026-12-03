#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;
using System;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("ascend")]
    [CommandAlias("asc")]
    [CommandDescription("Ascend X \"meters\".")]
    [RegisterCommandPermission("uessentials.ascend")]
    public class CommandAscend : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandAscend(IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer, IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.ascend");

            if (Context.Parameters.Count > 0 && !float.TryParse(Context.Parameters[0], out _))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[0]]);
                return;
            }

            var player = user.Player;

            if (Context.Parameters.Count == 0)
            {
                await UniTask.SwitchToMainThread();
                // Raycast up
                if (Physics.Raycast(player.Player.transform.position, Vector3.up, out RaycastHit raycastHit, 1000, RayMasks.BLOCK_COLLISION & ~RayMasks.CLIP))
                {
                    if (raycastHit.transform == null)
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["ASCEND_NOTHING_ABOVE"]);
                        return;
                    }

                    var yDelta = raycastHit.point.y - player.Player.transform.position.y;

                    player.Player.teleportToLocationUnsafe(raycastHit.point + Vector3.up, player.Player.transform.rotation.eulerAngles.y);

                    await Context.Actor.PrintHintAsync(m_StringLocalizer["ASCENDED", yDelta]);
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["ASCEND_NOTHING_ABOVE"]);
                }
            }
            else
            {
                float amount = float.Parse(Context.Parameters[0]);

                if (amount <= 0)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["MUST_POSITIVE"]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                player.Player.teleportToLocationUnsafe(new Vector3(player.Player.transform.position.x, player.Player.transform.position.y + amount,
                                                                    player.Player.transform.position.z), player.Player.transform.rotation.eulerAngles.y);

                await Context.Actor.PrintHintAsync(m_StringLocalizer["ASCENDED", amount]);
            }
        }
    }
}



