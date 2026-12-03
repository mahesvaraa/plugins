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
    [Command("descend")]
    [CommandAlias("desc")]
    [CommandDescription("Descend X \"meters\".")]
    [RegisterCommandPermission("uessentials.descend")]
    public class CommandDescend : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandDescend(IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer, IServiceProvider serviceProvider) : base(serviceProvider)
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

            await CheckPermissionAsync("uessentials.descend");

            float amount = 0;
            if (Context.Parameters.Count > 0)
            {
                if (!float.TryParse(Context.Parameters[0], out amount))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[0]]);
                    return;
                }

                if (amount <= 0)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["MUST_POSITIVE"]);
                    return;
                }
            }

            await UniTask.SwitchToMainThread();

            var player = user.Player;

            if (Context.Parameters.Count == 0)
            {
                // Raycast down
                if (Physics.Raycast(player.Player.transform.position, Vector3.down, out RaycastHit raycastHit, 1000, RayMasks.BLOCK_COLLISION & ~RayMasks.CLIP))
                {
                    if (raycastHit.transform == null)
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["DESCEND_NOTHING_BELOW"]);
                        return;
                    }

                    var yDelta = player.Player.transform.position.y - raycastHit.point.y;

                    player.Player.teleportToLocationUnsafe(raycastHit.point, player.Player.transform.rotation.eulerAngles.y);

                    await Context.Actor.PrintHintAsync(m_StringLocalizer["DESCENDED", yDelta]);
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["DESCEND_NOTHING_BELOW"]);
                }
            }
            else
            {
                player.Player.teleportToLocationUnsafe(new Vector3(player.Player.transform.position.x, player.Player.transform.position.y - amount,
                                                                    player.Player.transform.position.z), player.Player.transform.rotation.eulerAngles.y);

                await Context.Actor.PrintHintAsync(m_StringLocalizer["DESCENDED", amount]);
            }
        }
    }
}

