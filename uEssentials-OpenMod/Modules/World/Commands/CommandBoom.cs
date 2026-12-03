#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.World.Commands
{
    [Command("boom")]
    [CommandAlias("explode")]
    [CommandDescription("Create an explosion on player's/given position")]
    [CommandSyntax("[player | * | x y z]")]
    [RegisterCommandPermission("uessentials.boom")]
    [RegisterCommandPermission("uessentials.boom.other")]
    [RegisterCommandPermission("uessentials.boom.coords")]
    public class CommandBoom : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandBoom(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                await CheckPermissionAsync("uessentials.boom");
                if (Context.Actor is not UnturnedUser self)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }

                await UniTask.SwitchToMainThread();
                var player = self.Player.Player;
                var ray = new Ray(player.look.aim.position, player.look.aim.forward);
                if (Physics.Raycast(ray, out var hit, 3000f, RayMasks.BLOCK_COLLISION))
                {
                    Explode(hit.point);
                }
                else
                {
                    Explode(player.transform.position);
                }
            }
            else if (Context.Parameters.Count == 1)
            {
                var targetStr = Context.Parameters[0];
                if (targetStr.Equals("*", StringComparison.OrdinalIgnoreCase))
                {
                    await CheckPermissionAsync("uessentials.boom.other");

                    var players = m_UnturnedUserDirectory.GetOnlineUsers().OfType<UnturnedUser>().ToList();
                    await UniTask.SwitchToMainThread();
                    foreach (var user in players)
                    {
                        if (user != Context.Actor)
                        {
                            Explode(user.Player.Player.transform.position);
                        }
                    }
                }
                else
                {
                    await CheckPermissionAsync("uessentials.boom.other");
                    var target = m_UnturnedUserDirectory.FindUser(targetStr, UserSearchMode.FindByNameOrId);
                    if (target == null)
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetStr]);
                        return;
                    }

                    await UniTask.SwitchToMainThread();
                    Explode(target.Player.Player.transform.position);
                }
            }
            else if (Context.Parameters.Count == 3)
            {
                await CheckPermissionAsync("uessentials.boom.coords");
                if (float.TryParse(Context.Parameters[0], out float x) &&
                    float.TryParse(Context.Parameters[1], out float y) &&
                    float.TryParse(Context.Parameters[2], out float z))
                {
                    await UniTask.SwitchToMainThread();
                    Explode(new Vector3(x, y, z));
                }
                else
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_COORDS", Context.Parameters[0], Context.Parameters[1], Context.Parameters[2]]);
                    return;
                }
            }
            else
            {
                throw new CommandWrongUsageException(Context);
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["BOOM_SUCCESS"]);
        }

        private void Explode(Vector3 pos)
        {
            const float DAMAGE = 200f;
            var effectAsset = Assets.find(EAssetType.EFFECT, 20) as EffectAsset;
            if (effectAsset != null)
            {
                EffectManager.triggerEffect(new TriggerEffectParameters(effectAsset)
                {
                    position = pos,
                    relevantDistance = EffectManager.INSANE,
                    reliable = true
                });
            }
            DamageTool.explode(pos, 10f, EDeathCause.GRENADE, CSteamID.Nil, DAMAGE, DAMAGE, DAMAGE, DAMAGE, DAMAGE, DAMAGE, DAMAGE, DAMAGE, out List<EPlayerKill> unused, EExplosionDamageType.CONVENTIONAL, 32f, true, false);
        }
    }
}


