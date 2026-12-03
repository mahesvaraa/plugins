using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AdvancedAIBots.Components;
using AdvancedAIBots.Models;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.Core.Helpers;
using OpenMod.API.Plugins;
using SDG.NetPak;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace AdvancedAIBots.Services
{
    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class AIBotManager : IAIBotManager, IAsyncDisposable
    {
        private readonly ILogger<AIBotManager> m_Logger;
        private readonly ILoggerFactory m_LoggerFactory;
        private readonly List<Player> m_Bots = new();
        private readonly Dictionary<string, DateTime> m_LastSpawnTimes = new();
        private readonly IPluginAccessor<AdvancedAIBotsPlugin> m_PluginAccessor;
        private bool m_IsDisposed;
        private uint m_SimulationFrame_Manager;
        private readonly System.Threading.CancellationTokenSource m_CancellationTokenSource = new();

        private readonly IConfiguration m_Configuration;
        private readonly IServiceProvider m_ServiceProvider;

        public IReadOnlyList<Player> Bots => m_Bots;

        public AIBotManager(
            IConfiguration configuration,
            IServiceProvider serviceProvider,
            ILogger<AIBotManager> logger,
            ILoggerFactory loggerFactory,
            IPluginAccessor<AdvancedAIBotsPlugin> pluginAccessor)
        {
            m_Configuration = configuration;
            m_ServiceProvider = serviceProvider;
            m_Logger = logger;
            m_LoggerFactory = loggerFactory;
            m_PluginAccessor = pluginAccessor;
            Provider.onEnemyConnected += OnPlayerConnected;
            DamageTool.onPlayerAllowedToDamagePlayer += OnPlayerAllowedToDamagePlayer;
            
            AsyncHelper.Schedule("Bot Spawn Loop", () => SpawnLoopAsync().AsTask());
        }

        private void OnPlayerAllowedToDamagePlayer(Player instigator, Player victim, ref bool isAllowed)
        {
            if (instigator == null || victim == null) return;

            // Если оба игрока являются ботами нашего плагина
            if (m_Bots.Contains(instigator) && m_Bots.Contains(victim))
            {
                // Если они в одной группе - запрещаем урон
                if (instigator.quests.isMemberOfSameGroupAs(victim))
                {
                    isAllowed = false;
                }
            }
        }

        private async UniTask SpawnLoopAsync()
        {
            var token = m_CancellationTokenSource.Token;
            while (!m_IsDisposed && !token.IsCancellationRequested)
            {
                try
                {
                    await UniTask.Delay(5000, cancellationToken: token);
                    m_SimulationFrame_Manager++;
                    
                    if (m_IsDisposed || token.IsCancellationRequested) break;
                    
                    var config = m_PluginAccessor.Instance?.Configuration?.Get<AIBotConfiguration>();
                    if (config == null || config.SpawnZones == null || config.SpawnZones.Count == 0) continue;

                    // Global max bots check
                    if (m_Bots.Count >= config.MaxBots) continue;

                    foreach (var zone in config.SpawnZones)
                    {
                        // Check if global limit reached during zone loop
                        if (m_Bots.Count >= config.MaxBots) break;

                        string zoneId = $"{zone.Position.X}_{zone.Position.Y}_{zone.Position.Z}_{zone.Radius}";
                        
                        if (m_LastSpawnTimes.TryGetValue(zoneId, out var lastSpawn) && 
                            (DateTime.UtcNow - lastSpawn).TotalSeconds < zone.SpawnInterval)
                        {
                            continue;
                        }

                        int currentInZone = m_Bots.Count(b => b != null && 
                            Vector3.Distance(b.transform.position, new Vector3(zone.Position.X, zone.Position.Y, zone.Position.Z)) <= zone.Radius);
                        
                        if (currentInZone < zone.MaxBots)
                        {
            var profile = config.Profiles.FirstOrDefault(p => p.Id == zone.ProfileId);
            if (profile != null)
            {
                Vector3 spawnPos = GetRandomPositionInZone(zone);
                m_Logger.LogInformation("Spawning bot profile {ProfileId} at {Position}", profile.Id, spawnPos);
                await SpawnBotAsync(profile, spawnPos, zone.Position.Rotation);
                m_LastSpawnTimes[zoneId] = DateTime.UtcNow;
            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, "Error in Bot Spawn Loop");
                }
            }
        }

        private Vector3 GetRandomPositionInZone(SpawnZone zone)
        {
            Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * zone.Radius;
            Vector3 pos = new Vector3(zone.Position.X + randomCircle.x, zone.Position.Y, zone.Position.Z + randomCircle.y);
            
            if (Math.Abs(zone.Position.Y) < 0.001f)
            {
                pos.y = LevelGround.getHeight(pos) + 0.5f;
            }
            
            return pos;
        }

        public async ValueTask DisposeAsync()
        {
            if (m_IsDisposed) return;
            m_IsDisposed = true;
            m_CancellationTokenSource.Cancel();

            Provider.onEnemyConnected -= OnPlayerConnected;
            DamageTool.onPlayerAllowedToDamagePlayer -= OnPlayerAllowedToDamagePlayer;

            if (System.Threading.Thread.CurrentThread != ThreadUtil.gameThread)
            {
                await UniTask.SwitchToMainThread();
            }
            
            RemoveAllBots();
            m_CancellationTokenSource.Dispose();
        }

        private void OnPlayerConnected(SteamPlayer player)
        {
            // Unturned server handles syncing existing players to newly connected players automatically
            // when it processes the login pipeline. Doing it here manually sends a second PlayerConnected
            // packet to the joining player containing the bot, causing the standing duplicate dummy bug.
        }

        public async UniTask<Player?> SpawnBotAsync(BotProfile profile, Vector3 position, float rotation)
        {
            m_Logger.LogInformation("SpawnBotAsync called for profile {ProfileId} at {Position}", profile.Id, position);
            await UniTask.SwitchToMainThread();

            var steamId = GetDeterministicId(Guid.NewGuid().ToString());
            var playerID = new SteamPlayerID(
                steamId,
                0,
                profile.PlayerName,
                "Soldier",
                "Bot",
                CSteamID.Nil,
                new byte[20]
            );

            var transportConnection = new NPCTransportConnection();
            var pending = CreateSteamPending(transportConnection, playerID, profile);

            // Set internal properties
            SetPendingProperty(pending, "hasProof", true);
            SetPendingProperty(pending, "hasGroup", true);
            SetPendingProperty(pending, "hasAuthentication", true);

            Provider.pending.Remove(pending);

            int channel = Provider.allocPlayerChannelId();
            NetId netId = Provider.ClaimNetIdBlockForNewPlayer();
            byte byteAngle = MeasurementTool.angleToByte(rotation);

            var bColor = ColorUtility.TryParseHtmlString(profile.Appearance.BeardColor, out var bc) ? bc : Color.black;

            SteamPlayer steamPlayer = CallAddPlayer(
                transportConnection, netId, playerID, position, byteAngle,
                pending.assignedPro, pending.assignedAdmin, channel, pending.face, pending.hair, pending.beard,
                pending.skin, pending.color, pending.markerColor, bColor, pending.hand,
                pending.shirtItem, pending.pantsItem, pending.hatItem, pending.backpackItem,
                pending.vestItem, pending.maskItem, pending.glassesItem, pending.skinItems,
                pending.skinTags, pending.skinDynamicProps, EPlayerSkillset.NONE, pending.language,
                pending.lobbyID, EClientPlatform.Windows
            );

            if (steamPlayer == null || steamPlayer.player == null)
            {
                m_Logger.LogError($"Failed to spawn bot {profile.Id}");
                return null;
            }

            try
            {
                // steamPlayer.battlEyeId = -1; // Field removed in new Unturned version
                var field = typeof(SteamPlayer).GetField("battlEyeId", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                field?.SetValue(steamPlayer, -1);
                
                var config = m_PluginAccessor.Instance?.Configuration?.Get<AIBotConfiguration>() ?? new AIBotConfiguration();

                // Initialize player components immediately after spawn
                var initMethod = typeof(Player).GetMethod("InitializePlayer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (initMethod != null)
                {
                    initMethod.Invoke(steamPlayer.player, null);
                }
                else
                {
                    m_Logger.LogWarning("Could not find InitializePlayer method on Player component.");
                }

                // Установка здоровья бота из профиля
                steamPlayer.player.life.ReceiveHealth( (byte)Mathf.Clamp(profile.MaxHealth, 0, 100));

                // Настройка группы для бота (чтобы боты одного типа были в одной группе)
                CSteamID profileGroupId = GetDeterministicGroupId(profile.Id);
                GroupManager.getOrAddGroup(profileGroupId, profile.PlayerName + " Group", out _);
                steamPlayer.player.quests.ServerAssignToGroup(profileGroupId, EPlayerGroupRank.MEMBER, true);

                // Apply custom inventory size (Hands/Page 2)
                if (profile.Loot != null && profile.Loot.InventorySize != null)
                {
                    if (steamPlayer.player.inventory?.items != null && steamPlayer.player.inventory.items.Length > 2)
                    {
                        var hands = steamPlayer.player.inventory.items[2];
                        if (hands != null)
                        {
                            hands.resize(profile.Loot.InventorySize.Width, profile.Loot.InventorySize.Height);
                        }
                    }
                }

                // First, add the primary weapon and some ammo so it's guaranteed to be in loot and usable
                if (profile.Weapon != null && profile.Weapon.ItemID != 0 && steamPlayer.player.inventory != null)
                {
                    if (config.DebugLogging)
                        m_Logger.LogInformation($"Adding primary weapon {profile.Weapon.ItemID} and ammo {profile.Weapon.AmmoID} to bot {profile.Id}");
                    
                    steamPlayer.player.inventory.tryAddItem(new Item(profile.Weapon.ItemID, true), true);
                    if (profile.Weapon.AmmoID != 0)
                    {
                        for (int i = 0; i < 3; i++) // 3 extra magazines
                        {
                            steamPlayer.player.inventory.tryAddItem(new Item(profile.Weapon.AmmoID, true), true);
                        }
                    }
                }

                // Give random loot
                if (profile.Loot != null && profile.Loot.PossibleItems != null && profile.Loot.PossibleItems.Count > 0)
                {
                    int count = profile.Loot.RandomItemsCount;
                    if (config.DebugLogging)
                        m_Logger.LogInformation($"Adding {count} random items to bot {profile.Id}");

                    for (int i = 0; i < count; i++)
                    {
                        ushort randomItemId = profile.Loot.PossibleItems[UnityEngine.Random.Range(0, profile.Loot.PossibleItems.Count)];
                        if (randomItemId != 0 && steamPlayer.player.inventory != null)
                        {
                            // Используем ask=true, чтобы Unturned корректно обработал добавление предмета
                            bool added = steamPlayer.player.inventory.tryAddItem(new Item(randomItemId, true), true);
                            if (config.DebugLogging)
                                m_Logger.LogInformation($"Bot {profile.Id}: Added item {randomItemId} - {added}");
                        }
                    }
                }
                
                // Синхронизируем инвентарь (важно для корректного выпадения лута при смерти)
                if (steamPlayer.player.inventory != null)
                {
                    steamPlayer.player.inventory.sendStorage();
                }

                var ai = steamPlayer.player.gameObject.AddComponent<AIBotComponent>();
                var aiLogger = m_LoggerFactory.CreateLogger<AIBotComponent>();
                ai.Initialize(steamPlayer.player, profile, this, aiLogger, config);
                
                // Устанавливаем флаги, чтобы зомби считали бота полноценным игроком
                steamPlayer.player.movement.canAddSimulationResultsToUpdates = true;
                
                // Чтобы зомби видели бота, он не должен быть в режиме Vanish или игнорировать радиусы
                steamPlayer.player.movement.pluginSpeedMultiplier = 1.0f;
                if (config.DebugLogging)
                    m_Logger.LogInformation($"Bot {profile.Id} initialized with EnableZombieDefense: {profile.EnableZombieDefense}");

                m_Bots.Add(steamPlayer.player);
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"Error during bot {profile.Id} initialization after spawn");
                // Don't return null here, the player is already added to Provider
            }

            m_Logger.LogInformation($"Spawned bot '{profile.PlayerName}' ({profile.Id}) at {position}");
            
            NotifyAllPlayersAboutBot(steamPlayer.player);

            return steamPlayer.player;
        }

        private void NotifyAllPlayersAboutBot(Player bot)
        {
            foreach (var client in Provider.clients)
            {
                if (client == null || client.player == bot || client.transportConnection == null) continue;
                NotifyPlayerAboutBot(bot, client);
            }
        }

        private void NotifyPlayerAboutBot(Player bot, SteamPlayer target)
        {
            if (bot == null || target == null || target.transportConnection == null) return;

            var writeConnectedMessage = typeof(Provider).GetMethod("WriteConnectedMessage", BindingFlags.Static | BindingFlags.NonPublic);
            if (writeConnectedMessage == null)
            {
                m_Logger.LogError("WriteConnectedMessage method not found via reflection! Available methods:");
                foreach(var m in typeof(Provider).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)) {
                    if (m.Name.Contains("Connected") || m.Name.Contains("Player") || m.Name.Contains("Message")) {
                        string pStr = string.Join(", ", System.Linq.Enumerable.Select(m.GetParameters(), p => p.ParameterType.Name));
                        m_Logger.LogError($"- {m.Name}({pStr})");
                    }
                }
                return;
            }

            NetMessages.SendMessageToClient(EClientMessage.PlayerConnected, ENetReliability.Reliable, target.transportConnection, (NetPakWriter writer) =>
            {
                writeConnectedMessage.Invoke(null, new object[] { writer, bot.channel.owner, target });
            });

            // Send initial state
            bot.SendInitialPlayerState(new List<ITransportConnection> { target.transportConnection });
        }

        public void RemoveBot(Player player)
        {
            if (player == null) return;
            
            if (m_Bots.Contains(player))
            {
                m_Bots.Remove(player);
                m_Logger.LogInformation("Removing bot {PlayerName} ({SteamID})", player.name, player.channel.owner.playerID.steamID);
            }
            
            if (player.channel?.owner != null)
            {
                var steamId = player.channel.owner.playerID.steamID;
                if (System.Threading.Thread.CurrentThread != ThreadUtil.gameThread)
                {
                    AsyncHelper.RunSync(async () => await UniTask.SwitchToMainThread());
                }
                Provider.kick(steamId, "Bot removed");
            }
        }

        public void RemoveAllBots()
        {
            if (m_Bots.Count == 0) return;

            m_Logger.LogInformation($"Removing all {m_Bots.Count} bots.");
            
            if (System.Threading.Thread.CurrentThread != ThreadUtil.gameThread)
            {
                AsyncHelper.RunSync(async () => await UniTask.SwitchToMainThread());
            }

            foreach (var bot in m_Bots.ToList())
            {
                if (bot != null && bot.channel?.owner != null)
                {
                    Provider.kick(bot.channel.owner.playerID.steamID, "Removed by admin");
                }
            }
            m_Bots.Clear();
        }

        // Helper methods from DynamicNPC...
        private CSteamID GetDeterministicId(string seed)
        {
            using var md5 = System.Security.Cryptography.MD5.Create();
            byte[] hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(seed));
            ulong id = BitConverter.ToUInt64(hash, 0);
            // Ensure ID is in a safe range (e.g. 2,000,000,000 range for NPCs)
            id = (id % 1000000000) + 2000000000;
            return new CSteamID(id);
        }

        private CSteamID GetDeterministicGroupId(string seed)
        {
            using var md5 = System.Security.Cryptography.MD5.Create();
            byte[] hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes("group_" + seed));
            uint id = BitConverter.ToUInt32(hash, 0);
            // Ensure it's not a small number that might collide with naturally generated groups
            id = (id % 1000000) + 2000000;
            return new CSteamID(new AccountID_t(id), EUniverse.k_EUniversePublic, EAccountType.k_EAccountTypeConsoleUser);
        }

        private SteamPending CreateSteamPending(ITransportConnection transportConnection, SteamPlayerID playerID, BotProfile profile)
        {
            // Расширяем диапазоны рандома для лица и волос, так как в Unturned их теперь больше
            byte face = profile.Appearance.Face == -1 ? (byte)UnityEngine.Random.Range(0, 32) : (byte)profile.Appearance.Face;
            byte hair = profile.Appearance.Hair == -1 ? (byte)UnityEngine.Random.Range(0, 23) : (byte)profile.Appearance.Hair;
            byte beard = profile.Appearance.Beard == -1 ? (byte)UnityEngine.Random.Range(0, 16) : (byte)profile.Appearance.Beard;

            var skinColor = ColorUtility.TryParseHtmlString(profile.Appearance.SkinColor, out var sColor) ? sColor : Color.white;
            var hairColor = ColorUtility.TryParseHtmlString(profile.Appearance.HairColor, out var hColor) ? hColor : Color.black;
            var beardColor = ColorUtility.TryParseHtmlString(profile.Appearance.BeardColor, out var bColor) ? bColor : Color.black;

            var args = new object[]
            {
                transportConnection, playerID, false, face, hair,
                beard, skinColor, hairColor, Color.white, beardColor,
                false, 0UL, 0UL, 0UL, 0UL, 0UL, 0UL, 0UL, Array.Empty<ulong>(),
                EPlayerSkillset.NONE, "English", CSteamID.Nil, EClientPlatform.Windows
            };

            var pending = (SteamPending)typeof(SteamPending).GetConstructors()
                .First(c => c.GetParameters().Length == args.Length).Invoke(args);

            // Убеждаемся, что поля в pending установлены (некоторые версии Unturned могут не делать этого в конструкторе для NPC)
            var faceField = typeof(SteamPending).GetField("_face", BindingFlags.Instance | BindingFlags.NonPublic);
            faceField?.SetValue(pending, face);
            var hairField = typeof(SteamPending).GetField("_hair", BindingFlags.Instance | BindingFlags.NonPublic);
            hairField?.SetValue(pending, hair);
            var beardField = typeof(SteamPending).GetField("_beard", BindingFlags.Instance | BindingFlags.NonPublic);
            beardField?.SetValue(pending, beard);

            pending.shirtItem = profile.Clothing.Shirt;
            pending.pantsItem = profile.Clothing.Pants;
            pending.hatItem = profile.Clothing.Hat;
            pending.backpackItem = profile.Clothing.Backpack;
            pending.vestItem = profile.Clothing.Vest;
            pending.maskItem = profile.Clothing.Mask;
            pending.glassesItem = profile.Clothing.Glasses;
            
            pending.skinItems = Array.Empty<int>();
            pending.skinTags = Array.Empty<string>();
            pending.skinDynamicProps = Array.Empty<string>();
            
            pending.hasAuthentication = true;
            pending.hasProof = true;
            pending.hasGroup = true;

            return pending;
        }

        private void SetPendingProperty(SteamPending pending, string propertyName, object value)
        {
            var prop = typeof(SteamPending).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
            prop?.SetValue(pending, value);
        }

        private SteamPlayer CallAddPlayer(params object[] args)
        {
            var method = typeof(Provider).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .First(m => m.Name == "addPlayer" && m.GetParameters().Length == args.Length);
            return (SteamPlayer)method.Invoke(null, args);
        }
    }

    [OpenMod.API.Ioc.Service]
    public interface IAIBotManager
    {
        UniTask<Player?> SpawnBotAsync(BotProfile profile, Vector3 position, float rotation);
        void RemoveBot(Player player);
        void RemoveAllBots();
    }
}
