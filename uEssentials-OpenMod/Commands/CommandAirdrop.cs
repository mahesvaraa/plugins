using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Localization;
using OpenMod.API.Users;
using OpenMod.Core.Users;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.UnityEngine.Extensions;
using SDG.Unturned;
using UnityEngine;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("airdrop")]
    [CommandDescription("Calls in an airdrop")]
    [CommandSyntax("[here | player]")]
    public class CommandAirdrop : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUserManager m_UserManager;

        public CommandAirdrop(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUserManager userManager,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UserManager = userManager;
        }

        protected override async UniTask OnExecuteAsync()
        {
            Vector3 dropPos;
            string locationName = "random map node";

            if (Context.Parameters.Count > 0)
            {
                var targetStr = Context.Parameters[0];
                if (targetStr.Equals("here", StringComparison.OrdinalIgnoreCase))
                {
                    var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
                    if (unturnedPlayer != null)
                    {
                        dropPos = unturnedPlayer.Player.transform.position;
                        locationName = "your position";
                    }
                    else
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["airdrop:player_only"]);
                        return;
                    }
                }
                else
                {
                    // Try to find player by name
                    var targetUser = await m_UserManager.FindUserAsync(KnownActorTypes.Player, targetStr, UserSearchMode.FindByName);
                    if (targetUser is UnturnedUser unturnedTarget)
                    {
                        dropPos = unturnedTarget.Player.Player.transform.position;
                        locationName = $"player {unturnedTarget.DisplayName}";
                    }
                    else
                     {
                         // If not a player name, maybe it was meant to be a random node but user typed something else
                         var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
                         if (unturnedPlayer != null)
                         {
                            await unturnedPlayer.PrintHintAsync($"Player '{targetStr}' not found. Use '/airdrop here' or '/airdrop' for random location.");
                         }
                         else
                         {
                            await Context.Actor.PrintHintAsync($"Player '{targetStr}' not found.");
                         }
                         return;
                     }
                }
            }
            else
            {
                await UniTask.SwitchToMainThread();
                var nodes = AirdropDevkitNodeSystem.Get().GetAllNodes();
                if (nodes == null || nodes.Count == 0)
                {
                    await UniTask.SwitchToThreadPool();
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["airdrop:no_nodes"]);
                    return;
                }
                var node = nodes[UnityEngine.Random.Range(0, nodes.Count)];
                dropPos = node.transform.position;
                locationName = "a random map location";
                await UniTask.SwitchToThreadPool();
            }

            // Find a valid spawn table
            SpawnAsset? spawnAsset = null;
            await UniTask.SwitchToMainThread();
            
            // Try to find a spawn asset from any node
            var allNodes = AirdropDevkitNodeSystem.Get().GetAllNodes();
            if (allNodes != null && allNodes.Count > 0)
            {
                foreach (var node in allNodes)
                {
                    if (node.id != 0)
                    {
                        spawnAsset = Assets.find(EAssetType.SPAWN, node.id) as SpawnAsset;
                        if (spawnAsset != null) break;
                    }
                }
            }

            // Fallback: look for any airdrop spawn asset if no node has a valid ID
            if (spawnAsset == null)
            {
                var allSpawnAssets = new List<SpawnAsset>();
                Assets.find(allSpawnAssets);
                spawnAsset = allSpawnAssets.FirstOrDefault(s => s.name != null && s.name.Contains("Airdrop", StringComparison.OrdinalIgnoreCase));
            }

            if (spawnAsset == null)
            {
                await UniTask.SwitchToThreadPool();
                await Context.Actor.PrintHintAsync(m_StringLocalizer["airdrop:no_spawn_table"]);
                return;
            }

            float speed = Provider.modeConfigData.Events.Airdrop_Speed;
            if (speed <= 0) speed = 100f; // Default speed if not set

            LevelManager.airdrop(dropPos, spawnAsset.id, speed);
            
            // Log for debugging
            Console.WriteLine($"[uEssentials] Airdrop called at {dropPos} using spawn asset {spawnAsset.id} ({spawnAsset.name}) with speed {speed}");
            
            await UniTask.SwitchToThreadPool();
            await Context.Actor.PrintHintAsync($"Calling in airdrop to {locationName} at X: {dropPos.x:F1}, Z: {dropPos.z:F1}");
        }
    }
}
