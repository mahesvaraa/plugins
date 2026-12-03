using System;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using GlobalStalkerZombie.Components;
using GlobalStalkerZombie.Services;
using Microsoft.Extensions.Logging;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace GlobalStalkerZombie.Commands
{
    [Command("stalker")]
    [CommandDescription("Global stalker zombie & mega boss control")]
    [CommandSyntax("<spawn [player]|boss [player] [minions]|stop|tp|status>")]
    public class StalkerCommand : UnturnedCommand
    {
        private readonly ILogger<StalkerCommand> m_Logger;

        public StalkerCommand(
            ILogger<StalkerCommand> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[Stalker]</color> Usage: /stalker <spawn [player]|boss [player] [minions]|stop|tp|status>");
                return;
            }

            string subCommand = Context.Parameters[0].ToLowerInvariant();

            switch (subCommand)
            {
                case "spawn":
                    await HandleSpawn();
                    break;

                case "boss":
                case "mega":
                case "event":
                    await HandleBoss();
                    break;

                case "stop":
                    await HandleStop();
                    break;

                case "tp":
                    await HandleTeleport();
                    break;

                case "status":
                    await HandleStatus();
                    break;

                default:
                    await Context.Actor.PrintMessageAsync($"<color=red>[Stalker]</color> Unknown subcommand '{subCommand}'. Usage: /stalker <spawn|boss|stop|tp|status>");
                    break;
            }
        }

        private async UniTask HandleSpawn()
        {
            Player? targetPlayer = null;

            if (Context.Parameters.Count > 1)
            {
                targetPlayer = ResolvePlayer(Context.Parameters[1]);
                if (targetPlayer == null)
                {
                    await Context.Actor.PrintMessageAsync($"<color=red>[Stalker]</color> Player '{Context.Parameters[1]}' not found online.");
                    return;
                }
            }
            else
            {
                if (Context.Actor is UnturnedUser user)
                {
                    targetPlayer = user.Player.Player;
                }
                else
                {
                    await Context.Actor.PrintMessageAsync("<color=red>[Stalker]</color> Console must specify a target player: /stalker spawn <player>");
                    return;
                }
            }

            var manager = StalkerZombieManager.Instance;
            if (manager == null)
            {
                await Context.Actor.PrintMessageAsync("<color=red>[Stalker]</color> StalkerZombieManager service is not available.");
                return;
            }

            var (success, message) = await manager.SpawnStalkerAsync(targetPlayer);
            if (success)
            {
                await Context.Actor.PrintMessageAsync($"<color=green>[Stalker]</color> {message}");
            }
            else
            {
                await Context.Actor.PrintMessageAsync($"<color=red>[Stalker]</color> Failed to spawn: {message}");
            }
        }

        private async UniTask HandleBoss()
        {
            Player? targetPlayer = null;
            int? customMinions = null;

            // Supported syntax:
            // /stalker boss
            // /stalker boss <minions> (e.g. /stalker boss 5)
            // /stalker boss <player> (e.g. /stalker boss blank)
            // /stalker boss <player> <minions> (e.g. /stalker boss blank 6)

            if (Context.Parameters.Count > 2)
            {
                targetPlayer = ResolvePlayer(Context.Parameters[1]);
                if (targetPlayer == null)
                {
                    await Context.Actor.PrintMessageAsync($"<color=red>[Stalker]</color> Player '{Context.Parameters[1]}' not found online.");
                    return;
                }

                if (int.TryParse(Context.Parameters[2], out int count))
                {
                    customMinions = count;
                }
            }
            else if (Context.Parameters.Count == 2)
            {
                string arg = Context.Parameters[1];
                if (int.TryParse(arg, out int count))
                {
                    // /stalker boss 5 -> target is caller
                    customMinions = count;
                    if (Context.Actor is UnturnedUser user)
                    {
                        targetPlayer = user.Player.Player;
                    }
                    else
                    {
                        await Context.Actor.PrintMessageAsync("<color=red>[Stalker]</color> Console must specify player name: /stalker boss <player> [minions]");
                        return;
                    }
                }
                else
                {
                    // /stalker boss <player>
                    targetPlayer = ResolvePlayer(arg);
                    if (targetPlayer == null)
                    {
                        await Context.Actor.PrintMessageAsync($"<color=red>[Stalker]</color> Player '{arg}' not found online.");
                        return;
                    }
                }
            }
            else
            {
                // /stalker boss -> target is caller, default minions from config
                if (Context.Actor is UnturnedUser user)
                {
                    targetPlayer = user.Player.Player;
                }
                else
                {
                    await Context.Actor.PrintMessageAsync("<color=red>[Stalker]</color> Console must specify player name: /stalker boss <player> [minions]");
                    return;
                }
            }

            var manager = StalkerZombieManager.Instance;
            if (manager == null)
            {
                await Context.Actor.PrintMessageAsync("<color=red>[Stalker]</color> StalkerZombieManager service is not available.");
                return;
            }

            var (success, message) = await manager.SpawnBossEventAsync(targetPlayer, customMinions);
            if (success)
            {
                await Context.Actor.PrintMessageAsync($"<color=red><b>[STALKER BOSS EVENT]</b></color> <color=green>{message}</color>");
            }
            else
            {
                await Context.Actor.PrintMessageAsync($"<color=red>[Stalker]</color> Failed to spawn boss event: {message}");
            }
        }

        private async UniTask HandleStop()
        {
            var manager = StalkerZombieManager.Instance;
            if (manager == null)
            {
                await Context.Actor.PrintMessageAsync("<color=red>[Stalker]</color> StalkerZombieManager service is not available.");
                return;
            }

            var (success, message) = await manager.StopStalkerAsync();
            if (success)
            {
                await Context.Actor.PrintMessageAsync($"<color=green>[Stalker]</color> {message}");
            }
            else
            {
                await Context.Actor.PrintMessageAsync($"<color=yellow>[Stalker]</color> {message}");
            }
        }

        private async UniTask HandleTeleport()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintMessageAsync("<color=red>[Stalker]</color> Only in-game players can use /stalker tp.");
                return;
            }

            var manager = StalkerZombieManager.Instance;
            if (manager == null || !manager.IsStalkerActive || manager.CurrentStalker == null)
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[Stalker]</color> No active stalker or boss found.");
                return;
            }

            Vector3 targetPos = manager.CurrentStalker.transform.position;
            user.Player.Player.teleportToLocation(targetPos + Vector3.up * 0.5f, 0f);
            await Context.Actor.PrintMessageAsync($"<color=green>[Stalker]</color> Teleported to stalker/boss at {targetPos}.");
        }

        private async UniTask HandleStatus()
        {
            var manager = StalkerZombieManager.Instance;
            if (manager == null)
            {
                await Context.Actor.PrintMessageAsync("<color=red>[Stalker]</color> StalkerZombieManager service is not available.");
                return;
            }

            if (!manager.IsStalkerActive)
            {
                await Context.Actor.PrintMessageAsync("<color=yellow>[Stalker]</color> Status: INACTIVE (no stalkers currently hunting).");
                return;
            }

            var targetPlayer = PlayerTool.getPlayer(manager.CurrentTargetSteamId);
            byte bound = manager.CurrentStalkerBound ?? 0;
            bool isAwakeInHashSet = StalkerReflectionCache.RegionsWithPlayers?.Contains(bound) ?? false;

            string targetName = targetPlayer != null
                ? targetPlayer.channel.owner.playerID.characterName
                : $"SteamID:{manager.CurrentTargetSteamId}";

            byte targetNav = targetPlayer?.movement != null
                ? StalkerReflectionCache.GetPlayerNav(targetPlayer.movement)
                : (byte)255;

            var boss = manager.BossStalker;
            var minions = manager.ActiveStalkers.Where(s => s != null && s.IsActive && !s.IsBoss).ToList();

            await Context.Actor.PrintMessageAsync("<color=cyan>====== [Stalker Group Diagnostics] ======</color>");
            await Context.Actor.PrintMessageAsync($"Bound: {bound} | Awake In RegionsWithPlayers: {isAwakeInHashSet} | Target: {targetName} (Nav: {targetNav})");
            await Context.Actor.PrintMessageAsync($"Total Active Stalkers: {manager.ActiveCount}");

            if (boss?.Zombie != null)
            {
                ushort hp = StalkerReflectionCache.GetZombieHealth(boss.Zombie);
                ushort maxHp = StalkerReflectionCache.GetZombieMaxHealth(boss.Zombie);
                float dist = targetPlayer != null ? Vector3.Distance(boss.Zombie.transform.position, targetPlayer.transform.position) : -1f;
                await Context.Actor.PrintMessageAsync($"<color=red>[BOSS]</color> Speciality: {boss.Zombie.speciality} | HP: {hp}/{maxHp} | Pos: {boss.Zombie.transform.position} | Dist: {dist:F1}m");
            }

            if (minions.Count > 0)
            {
                await Context.Actor.PrintMessageAsync($"<color=orange>[MINIONS]</color> Count: {minions.Count} alive");
                foreach (var m in minions.Take(3))
                {
                    if (m?.Zombie != null)
                    {
                        float dist = targetPlayer != null ? Vector3.Distance(m.Zombie.transform.position, targetPlayer.transform.position) : -1f;
                        await Context.Actor.PrintMessageAsync($"  - Minion id={m.Zombie.id} ({m.Zombie.speciality}) | Dist: {dist:F1}m");
                    }
                }
                if (minions.Count > 3)
                {
                    await Context.Actor.PrintMessageAsync($"  - ... and {minions.Count - 3} more minion(s)");
                }
            }

            await Context.Actor.PrintMessageAsync("<color=cyan>==========================================</color>");
        }

        private static Player? ResolvePlayer(string targetNameOrId)
        {
            if (ulong.TryParse(targetNameOrId, out ulong steamId))
            {
                var p = PlayerTool.getPlayer(new CSteamID(steamId));
                if (p != null) return p;
            }

            var direct = PlayerTool.getPlayer(targetNameOrId);
            if (direct != null) return direct;

            foreach (var client in Provider.clients)
            {
                if (client?.player != null &&
                    (client.playerID.characterName.IndexOf(targetNameOrId, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     client.playerID.playerName.IndexOf(targetNameOrId, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return client.player;
                }
            }

            return null;
        }
    }
}
