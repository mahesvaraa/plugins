using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Autofac;
using Cysharp.Threading.Tasks;
using DynamicNPC.Patches;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using OpenMod.API.Ioc;
using OpenMod.API.Plugins;
using OpenMod.API.Users;
using OpenMod.Core.Helpers;
using OpenMod.Unturned.Users;
using SDG.NetPak;
using SDG.NetTransport;
using SDG.NetTransport.Loopback;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace DynamicNPC
{
    [PluginServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class NPCManager : INPCManager, IAsyncDisposable
    {
        private readonly ILifetimeScope m_LifetimeScope;
        private readonly ILogger<NPCManager> m_Logger;
        private readonly IPluginAccessor<DynamicNPCPlugin> m_PluginAccessor;
        private readonly IStringLocalizerFactory m_StringLocalizerFactory;
        private IStringLocalizer? m_StringLocalizer;
        private readonly List<Player> m_NpcPlayers;
        private readonly Dictionary<CSteamID, NPCConfig> m_NpcConfigs;
        private readonly Dictionary<CSteamID, DateTime> m_InteractionCooldowns;
        private bool m_IsDisposed;
        private System.Threading.CancellationTokenSource? m_SpawnCts;

        public static HashSet<CSteamID> NpcSteamIds { get; } = new HashSet<CSteamID>();

        private UnturnedUserProvider UserProvider => m_LifetimeScope.Resolve<IUserManager>().UserProviders
            .OfType<UnturnedUserProvider>().FirstOrDefault()!;

        public NPCManager(
            ILifetimeScope lifetimeScope,
            ILogger<NPCManager> logger,
            IPluginAccessor<DynamicNPCPlugin> pluginAccessor,
            IStringLocalizerFactory stringLocalizerFactory)
        {
            m_LifetimeScope = lifetimeScope;
            m_Logger = logger;
            m_PluginAccessor = pluginAccessor;
            m_StringLocalizerFactory = stringLocalizerFactory;
            
            m_NpcPlayers = new List<Player>();
            m_NpcConfigs = new Dictionary<CSteamID, NPCConfig>();
            m_InteractionCooldowns = new Dictionary<CSteamID, DateTime>();

            DamageTool.damagePlayerRequested += OnDamagePlayerRequested;
            DamageTool.onPlayerAllowedToDamagePlayer += OnPlayerAllowedToDamagePlayer;
            Provider.onEnemyConnected += OnEnemyConnected;
            AsyncHelper.Schedule("NPC Timeout Preventer", PreventTimeoutTask);
            AsyncHelper.Schedule("NPC Proximity Checker", NPCProximityTask);
        }

        private void OnEnemyConnected(SteamPlayer player)
        {
            // При подключении нового игрока нужно отправить ему текущие позы всех NPC,
            // так как жесты (REST, SURRENDER и т.д.) не синхронизируются игрой автоматически для новых игроков.
            foreach (var npcPlayer in m_NpcPlayers)
            {
                if (npcPlayer == null || npcPlayer.channel == null) continue;
                if (m_NpcConfigs.TryGetValue(npcPlayer.channel.owner.playerID.steamID, out var config))
                {
                    ApplyNpcPose(npcPlayer, config, player);
                }
            }
        }

        private void OnPlayerAllowedToDamagePlayer(Player instigator, Player victim, ref bool isAllowed)
        {
            if (victim == null) return;

            // If victim is our NPC, always allow damage check (so damagePlayerRequested fires)
            if (m_NpcConfigs.ContainsKey(victim.channel.owner.playerID.steamID))
            {
                isAllowed = true;
            }
        }

        private void OnDamagePlayerRequested(ref DamagePlayerParameters parameters, ref bool shouldAllow)
        {
            if (parameters.player == null) return;

            // m_Logger.LogInformation($"DynamicNPC: Damage requested for {parameters.player.channel.owner.playerID.playerName} by {parameters.killer}");

            // Check if victim is our NPC
            if (m_NpcConfigs.TryGetValue(parameters.player.channel.owner.playerID.steamID, out var config))
            {
                m_Logger.LogInformation($"DynamicNPC: Intercepted damage for NPC {config.PlayerName} (Cause: {parameters.cause})");
                shouldAllow = false;

                if (parameters.cause == EDeathCause.PUNCH || parameters.cause == EDeathCause.MELEE)
                {
                    var attacker = PlayerTool.getPlayer(parameters.killer);
                    if (attacker != null)
                    {
                        var dialogueTarget = parameters.player.GetComponent<DynamicNPCDialogueTargetComponent>();
                        if (dialogueTarget != null)
                        {
                            var dialogueAsset = dialogueTarget.FindStartingDialogueAsset();
                            if (dialogueAsset != null)
                            {
                                m_Logger.LogInformation($"DynamicNPC: Opening dialogue {dialogueAsset.name} for {attacker.channel.owner.playerID.playerName}");
                                OpenDialogueForPlayer(attacker, dialogueTarget, dialogueAsset);
                            }
                            else
                            {
                                m_Logger.LogWarning($"DynamicNPC: Dialogue asset not found for NPC {config.PlayerName} (GUID: {config.DialogueGuid})");
                            }
                        }
                        else
                        {
                            m_Logger.LogWarning($"DynamicNPC: DynamicNPCDialogueTargetComponent not found on NPC {config.PlayerName}");
                        }
                    }
                    else
                    {
                        m_Logger.LogWarning($"DynamicNPC: Attacker not found for damage on NPC {config.PlayerName}");
                    }
                }
            }
        }

        private void OpenDialogueForPlayer(Player player, IDialogueTarget dialogueTarget, DialogueAsset dialogueAsset)
        {
            var availableMessage = dialogueAsset.GetAvailableMessage(player);
            if (availableMessage == null) return;

            player.quests.DialogueTarget = dialogueTarget;
            player.quests.serverCurrentDialogueAsset = dialogueAsset;
            player.quests.serverCurrentDialogueMessage = availableMessage;
            player.quests.serverCurrentVendorAsset = null;
            player.quests.serverDefaultNextDialogueAsset = availableMessage.FindPrevDialogueAsset();

            // Используем SendTalkWithNpcResponse вместо SendOpenDialogue, чтобы клиент знал о цели диалога (NPC)
            // Это позволит клиенту отображать имя NPC в UI.
            var sendTalkWithNpcResponse = typeof(PlayerQuests).GetField("SendTalkWithNpcResponse", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (sendTalkWithNpcResponse != null)
            {
                var method = (ClientInstanceMethod<NetId, Guid, byte, bool>)sendTalkWithNpcResponse.GetValue(null);
                
                // NetId цели диалога. Для игрока это NetId его трансформа (NetId игрока + 1)
                NetId targetNetId = dialogueTarget.GetDialogueTargetNetId();
                
                method.Invoke(player.quests.GetNetId(), ENetReliability.Reliable, player.channel.GetOwnerTransportConnection(), targetNetId, dialogueAsset.GUID, availableMessage.index, player.quests.serverDefaultNextDialogueAsset != null);
                
                m_Logger.LogInformation($"DynamicNPC: Отправлен RPC SendTalkWithNpcResponse игроку {player.channel.owner.playerID.playerName} для NPC {dialogueTarget.GetDialogueTargetDebugName()} (NetId: {targetNetId})");
            }
            else
            {
                m_Logger.LogError("DynamicNPC: Не удалось найти поле SendTalkWithNpcResponse в PlayerQuests!");
            }

            availableMessage.ApplyConditions(player);
            availableMessage.GrantRewards(player);
        }

        private DynamicNPCConfiguration? m_Config;

        public async UniTask SpawnNPCsAsync(DynamicNPCConfiguration config)
        {
            if (config?.Npcs == null)
            {
                m_Logger.LogWarning("NPC configuration is null or contains no NPCs.");
                return;
            }

            // Отменяем предыдущий спавн, если он идет
            m_SpawnCts?.Cancel();
            m_SpawnCts?.Dispose();
            m_SpawnCts = new System.Threading.CancellationTokenSource();
            var token = m_SpawnCts.Token;

            m_Config = config;
            
            // Сначала очищаем ВСЕХ существующих NPC, даже тех, которых нет в нашем списке m_NpcPlayers
            // (например, оставшихся после неудачного reload)
            await UniTask.SwitchToMainThread();
            ClearAllNpcsFromServer();

            // Ждем немного перед началом спавна
            m_Logger.LogInformation("DynamicNPC: Ожидание 3 секунд перед началом спавна NPC...");
            try 
            {
                await UniTask.Delay(3000, cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            m_Logger.LogInformation($"DynamicNPC: Начинаю последовательный спавн {config.Npcs.Count} NPC...");

            foreach (var npcConfig in config.Npcs)
            {
                if (m_IsDisposed || token.IsCancellationRequested) break;

                try
                {
                    await SpawnNPCAsync(npcConfig);
                    await UniTask.Delay(500, cancellationToken: token); 
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    m_Logger.LogError(ex, $"Failed to spawn NPC {npcConfig.Id}");
                }
            }
            
            m_Logger.LogInformation("DynamicNPC: Все NPC из конфига обработаны.");
        }

        private void ClearAllNpcsFromServer()
        {
            m_Logger.LogInformation("DynamicNPC: Принудительная очистка всех NPC с сервера...");
            
            // Создаем копию списка, так как kick модифицирует Provider.clients
            var allClients = Provider.clients.ToList();
            int kickedCount = 0;

            foreach (var client in allClients)
            {
                if (client == null) continue;
                
                // Проверяем, является ли клиент NPC через NPCTransportConnection или наш реестр
                bool isNpc = client.transportConnection is NPCTransportConnection || NpcRegistry.IsNpc(client.playerID.steamID);
                
                if (isNpc)
                {
                    try
                    {
                        Provider.kick(client.playerID.steamID, "DynamicNPC Reload");
                        kickedCount++;
                    }
                    catch (Exception ex)
                    {
                        m_Logger.LogError($"DynamicNPC: Ошибка при удалении NPC {client.playerID.playerName}: {ex.Message}");
                    }
                }
            }

            m_NpcPlayers.Clear();
            m_NpcConfigs.Clear();
            NpcSteamIds.Clear();
            NpcRegistry.NpcSteamIds.Clear();
            NpcRegistry.NpcNameColors.Clear();
            NpcRegistry.NpcDisableBlood.Clear();

            if (kickedCount > 0)
            {
                m_Logger.LogInformation($"DynamicNPC: Удалено {kickedCount} NPC перед спавном.");
            }
        }

        private async UniTask SpawnNPCAsync(NPCConfig config)
        {
            if (m_Config == null) return;
            await UniTask.SwitchToMainThread();
            
            // Wait for AnimalManager and other systems to be ready
            int readyAttempts = 0;
            while (readyAttempts < 50)
            {
                if (AnimalManager.animals != null && ItemManager.manager != null && ObjectManager.manager != null)
                {
                    break;
                }
                if (m_Config.DebugLogging) m_Logger.LogInformation("DynamicNPC: Waiting for Unturned managers to initialize...");
                await UniTask.Delay(500);
                readyAttempts++;
            }

            if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Начинаю спавн NPC {config.Id} ({config.PlayerName})...");

            var position = new Vector3(config.Position.X, config.Position.Y, config.Position.Z);
            
            float finalY;
            // Если Y = 0, ищем ближайшую поверхность под ногами (авто-привязка к земле)
            if (Math.Abs(config.Position.Y) < 0.001f)
            {
                float terrainHeight = LevelGround.getHeight(position);
                finalY = terrainHeight;

                // Пускаем луч сверху вниз, чтобы найти крышу или пол здания
                if (Physics.Raycast(position + Vector3.up * 100f, Vector3.down, out var hit, 200f, RayMasks.BLOCK_COLLISION))
                {
                    finalY = Math.Max(terrainHeight, hit.point.y);
                    if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Авто-спавн {config.Id}: найдена поверхность на {hit.point.y}. Terrain height: {terrainHeight}");
                }
                else
                {
                    m_Logger.LogWarning($"DynamicNPC: Авто-спавн {config.Id}: Raycast НЕ НАШЕЛ поверхность. Использую Terrain height.");
                }
                finalY += m_Config.GroundOffset;
            }
            else
            {
                // Если Y задан (не 0), используем его как точную координату
                finalY = config.Position.Y;
                if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Спавн {config.Id} по точной координате Y: {finalY}");
            }
            
            // Pivot для игроков находится в ногах. Применяем дополнительный YOffset из конфига NPC.
            position.y = finalY + config.Position.YOffset; 
            if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Финальная позиция для {config.Id}: {position} (YOffset: {config.Position.YOffset})");

            // Генерируем ID бота на основе его конфига (детерминированно)
            var steamId = GetDeterministicId(config.Id);
            if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Назначен SteamID: {steamId}");
            var playerID = new SteamPlayerID(
                steamId,
                0,
                config.PlayerName,
                config.CharacterName,
                config.CharacterName,
                CSteamID.Nil,
                new byte[20] // HWID
            );

            // Создаем SteamPending
            var transportConnection = new NPCTransportConnection();
            var pending = CreateSteamPending(transportConnection, playerID, config);
            
            // Устанавливаем свойства через рефлексию
            SetPendingProperty(pending, "hasProof", true);
            SetPendingProperty(pending, "hasGroup", true);
            SetPendingProperty(pending, "hasAuthentication", true);
            
            // ВАЖНО: Указываем, что это бот
            // Примечание: Мы используем Harmony патч для PlayerDashboardInformationUI, чтобы скрыть NPC из списка игроков,
            // так как прямого свойства isBot в SteamPlayer/SteamPending может не быть в текущей версии API.
            
            // Вместо Provider.accept используем прямую инициализацию, чтобы задать позицию сразу
            // и избежать проблем с загрузкой сохранений или случайным спавном.
            
            Provider.pending.Remove(pending);
            if (transportConnection != null)
            {
                var transportToPendingMap = typeof(Provider).GetField("_transportConnectionToPendingPlayerMap", BindingFlags.Static | BindingFlags.NonPublic);
                if (transportToPendingMap != null)
                {
                    var map = (Dictionary<ITransportConnection, SteamPending>)transportToPendingMap.GetValue(null);
                    map.Remove(transportConnection);
                }
            }

            int channel = Provider.allocPlayerChannelId();
            NetId netId = Provider.ClaimNetIdBlockForNewPlayer();
            byte byteAngle = MeasurementTool.angleToByte(config.Rotation);

            if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Вызываю Provider.addPlayer для {config.Id} в {position}, угол {config.Rotation} (byte: {byteAngle})...");

            var beardColor = ColorUtility.TryParseHtmlString(config.Appearance.BeardColor, out var bColor) ? bColor : UnityEngine.Color.black;
            var skillset = Enum.TryParse<EPlayerSkillset>(config.Profile.Skillset, true, out var ss) ? ss : EPlayerSkillset.NONE;

            SteamPlayer steamPlayer = CallAddPlayer(
                transportConnection,
                netId,
                playerID,
                position,
                byteAngle,
                pending.assignedPro,
                pending.assignedAdmin,
                channel,
                pending.face,
                pending.hair,
                pending.beard,
                pending.skin,
                pending.color,
                pending.markerColor,
                beardColor,
                pending.hand,
                pending.shirtItem,
                pending.pantsItem,
                pending.hatItem,
                pending.backpackItem,
                pending.vestItem,
                pending.maskItem,
                pending.glassesItem,
                pending.skinItems,
                pending.skinTags,
                pending.skinDynamicProps,
                skillset,
                pending.language,
                pending.lobbyID,
                EClientPlatform.Windows
            );

            if (steamPlayer == null || steamPlayer.player == null)
            {
                m_Logger.LogError($"DynamicNPC: КРИТИЧЕСКАЯ ОШИБКА! NPC {config.Id} не был создан через addPlayer!");
                return;
            }

            steamPlayer.battlEyeId = Provider.allocBattlEyePlayerId();

            // КРИТИЧЕСКИ: Инициализация компонентов игрока (Skills, Input, Life и т.д.)
            // Без этого будут возникать NullReferenceException в FixedUpdate и других методах игры.
            try
            {
                var initializePlayerMethod = typeof(Player).GetMethod("InitializePlayer", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (initializePlayerMethod != null)
                {
                    initializePlayerMethod.Invoke(steamPlayer.player, null);
                    if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Вызван InitializePlayer для {config.Id}");
                }
                else
                {
                    m_Logger.LogWarning($"DynamicNPC: Не удалось найти метод InitializePlayer в классе Player для {config.Id}!");
                }
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"DynamicNPC: Ошибка при вызове InitializePlayer для {config.Id}");
            }

            // Дополнительно отключаем симуляцию ввода для NPC, чтобы сэкономить ресурсы и избежать лишних проверок
            try
            {
                var input = steamPlayer.player.input;
                var isDismissedField = typeof(PlayerInput).GetField("isDismissed", BindingFlags.Instance | BindingFlags.NonPublic);
                if (isDismissedField != null)
                {
                    isDismissedField.SetValue(input, true);
                }
            }
            catch { }

            var npcPlayer = steamPlayer.player;
            if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: NPC {config.Id} успешно заспавнен через addPlayer. Применяю настройки...");

            // Add Dialogue Target component
            npcPlayer.gameObject.AddComponent<DynamicNPCDialogueTargetComponent>().Initialize(npcPlayer, config);

            // Store custom name color for Harmony patch
            if (ColorUtility.TryParseHtmlString(config.Profile.NameColor, out var nameColor))
            {
                NpcRegistry.NpcNameColors[steamId] = nameColor;
            }

            // Apply Profile Reputation
            if (npcPlayer.skills != null)
            {
                int repValue = 0;
                if (int.TryParse(config.Profile.Reputation, out int val))
                {
                    repValue = val;
                }
                else
                {
                    switch (config.Profile.Reputation.ToLower())
                    {
                        case "villain": repValue = -200; break;
                        case "bandit": repValue = -100; break;
                        case "gangster": repValue = -33; break;
                        case "outlaw": repValue = -8; break;
                        case "thug": repValue = -1; break;
                        case "neutral": repValue = 0; break;
                        case "vigilante": repValue = 1; break;
                        case "constable": repValue = 8; break;
                        case "deputy": repValue = 33; break;
                        case "sheriff": repValue = 100; break;
                        case "paragon": repValue = 200; break;
                        default: repValue = 0; break;
                    }
                }

                npcPlayer.skills.askRep(repValue);
                if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Applied reputation {repValue} ({config.Profile.Reputation}) to {config.Id}");
            }

            // Register NPC
            m_NpcPlayers.Add(npcPlayer);
            m_NpcConfigs[steamId] = config;
            NpcSteamIds.Add(steamId);
            NpcRegistry.NpcSteamIds.Add(steamId);
            // КРИТИЧЕСКИ: Устанавливаем поворот.
            // 1. Сначала ставим transform напрямую
            npcPlayer.transform.rotation = Quaternion.Euler(0, config.Rotation, 0);

            // 2. Используем телепорт для синхронизации позиции и базового вращения в системах Unturned
            npcPlayer.teleportToLocationUnsafe(position, config.Rotation);

            // ПРИНУДИТЕЛЬНОЕ ОБНОВЛЕНИЕ ОДЕЖДЫ
            try
            {
                if (npcPlayer.clothing != null && npcPlayer.clothing.thirdClothes != null)
                {
                    // Устанавливаем одежду на серверной стороне (HumanClothes)
                    npcPlayer.clothing.thirdClothes.shirt = config.Clothing.Shirt;
                    npcPlayer.clothing.thirdClothes.pants = config.Clothing.Pants;
                    npcPlayer.clothing.thirdClothes.hat = config.Clothing.Hat;
                    npcPlayer.clothing.thirdClothes.backpack = config.Clothing.Backpack;
                    npcPlayer.clothing.thirdClothes.vest = config.Clothing.Vest;
                    npcPlayer.clothing.thirdClothes.mask = config.Clothing.Mask;
                    npcPlayer.clothing.thirdClothes.glasses = config.Clothing.Glasses;
                    
                    // Применяем изменения визуально на сервере
                    npcPlayer.clothing.thirdClothes.apply();
                    
                    // Синхронизируем одежду со всеми клиентами через официальный метод
                    npcPlayer.clothing.updateClothes(
                        config.Clothing.Shirt, 100, new byte[0],
                        config.Clothing.Pants, 100, new byte[0],
                        config.Clothing.Hat, 100, new byte[0],
                        config.Clothing.Backpack, 100, new byte[0],
                        config.Clothing.Vest, 100, new byte[0],
                        config.Clothing.Mask, 100, new byte[0],
                        config.Clothing.Glasses, 100, new byte[0]
                    );
                }
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"DynamicNPC: Ошибка при принудительном обновлении одежды для {config.Id}");
            }

            // ВАЖНО: Уведомляем игроков ПОСЛЕ того, как все параметры (включая телепорт) установлены
            // Используем UniTask.Void, чтобы не блокировать основной поток, но дождаться кадра Unity
            NotifyAllPlayersAboutNPCAsync(steamPlayer).Forget();

            // Применяем позу
            ApplyNpcPose(npcPlayer, config);
            
            // КРИТИЧЕСКИ: Форсируем поворот в самом конце, после позы и уведомления
            ApplyRotationForce(npcPlayer, config.Rotation);
            
            // Disable movement and gravity
            if (npcPlayer.movement != null)
            {
                npcPlayer.movement.sendPluginSpeedMultiplier(0);
            }

            // Apply Zombies Ignore
            if (config.ZombiesIgnore)
            {
                // Проверяем, нет ли уже компонента, чтобы не дублировать
                if (npcPlayer.gameObject.GetComponent<DynamicNPC.Components.ZombieIgnoreComponent>() == null)
                {
                    var ignoreComp = npcPlayer.gameObject.AddComponent<DynamicNPC.Components.ZombieIgnoreComponent>();
                    ignoreComp.IgnoreZombies = true;
                }
            }

            // Register Disable Blood for Harmony Patch
            if (config.DisableBlood)
            {
                NpcRegistry.NpcDisableBlood.Add(steamId);
            }

            m_Logger.LogInformation($"DynamicNPC: NPC {config.Id} ({config.PlayerName}) ПОЛНОСТЬЮ ГОТОВ в {position}");
        }

        private void ApplyNpcPose(Player npcPlayer, NPCConfig config, SteamPlayer? targetPlayer = null)
        {
            if (npcPlayer == null) return;

            // Если указан конкретный игрок, шлем только ему. Если нет - всем.
            bool sendToAll = (targetPlayer == null);
            
            // 1. Сначала СТОПАЕМ все возможные длительные анимации, чтобы они не "залипали"
            if (sendToAll)
            {
                npcPlayer.animator.sendGesture(EPlayerGesture.REST_STOP, true);
                npcPlayer.animator.sendGesture(EPlayerGesture.SURRENDER_STOP, true);
                npcPlayer.animator.sendGesture(EPlayerGesture.ARREST_STOP, true);
                npcPlayer.animator.sendGesture(EPlayerGesture.INVENTORY_STOP, true);
            }
            // (Для одного игрока стопать не обязательно, если он только зашел, у него и так NONE)

            string poseStr = config.Pose.ToUpper();
            string stanceStr = config.Stance.ToUpper();

            bool poseApplied = false;

            // 2. Обработка ENPCPose (маппинг на состояния игрока)
            if (Enum.TryParse<ENPCPose>(poseStr, true, out var npcPose))
            {
                poseApplied = true;
                switch (npcPose)
                {
                    case ENPCPose.STAND:
                        npcPlayer.stance.checkStance(EPlayerStance.STAND, sendToAll);
                        break;
                    case ENPCPose.CROUCH:
                        npcPlayer.stance.checkStance(EPlayerStance.CROUCH, sendToAll);
                        break;
                    case ENPCPose.PRONE:
                        npcPlayer.stance.checkStance(EPlayerStance.PRONE, sendToAll);
                        break;
                    case ENPCPose.SIT:
                    case ENPCPose.REST:
                        npcPlayer.stance.checkStance(EPlayerStance.CROUCH, sendToAll);
                        SendGestureTargeted(npcPlayer, EPlayerGesture.REST_START, targetPlayer);
                        break;
                    case ENPCPose.SURRENDER:
                        SendGestureTargeted(npcPlayer, EPlayerGesture.SURRENDER_START, targetPlayer);
                        break;
                    case ENPCPose.UNDER_ARREST:
                        SendGestureTargeted(npcPlayer, EPlayerGesture.ARREST_START, targetPlayer);
                        break;
                    case ENPCPose.ASLEEP:
                        npcPlayer.stance.checkStance(EPlayerStance.PRONE, sendToAll);
                        break;
                    case ENPCPose.PASSIVE:
                        npcPlayer.stance.checkStance(EPlayerStance.STAND, sendToAll);
                        break;
                }
            }
            else if (Enum.TryParse<EPlayerGesture>(poseStr, true, out var gesture))
            {
                poseApplied = true;
                SendGestureTargeted(npcPlayer, gesture, targetPlayer);
            }

            // 3. Обработка Stance
            if (!poseApplied || (poseStr != "SIT" && poseStr != "REST" && poseStr != "ASLEEP"))
            {
                if (Enum.TryParse<EPlayerStance>(stanceStr, true, out var stance))
                {
                    if (stance != EPlayerStance.SITTING && stance != EPlayerStance.DRIVING)
                    {
                        npcPlayer.stance.checkStance(stance, sendToAll);
                    }
                    else if (stance == EPlayerStance.SITTING)
                    {
                        npcPlayer.stance.checkStance(EPlayerStance.CROUCH, sendToAll);
                        SendGestureTargeted(npcPlayer, EPlayerGesture.REST_START, targetPlayer);
                    }
                }
            }
        }

        private void SendGestureTargeted(Player npcPlayer, EPlayerGesture gesture, SteamPlayer? targetPlayer)
        {
            if (targetPlayer != null)
            {
                // Используем рефлексию для вызова SendGesture.Invoke, так как штатный sendGesture шлет либо всем, либо всем кроме владельца
                var sendGestureMethod = typeof(PlayerAnimator).GetField("SendGesture", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
                if (sendGestureMethod != null)
                {
                    var invokeMethod = sendGestureMethod.GetType().GetMethod("Invoke", new[] { typeof(NetId), typeof(ENetReliability), typeof(ITransportConnection), typeof(EPlayerGesture) });
                    invokeMethod?.Invoke(sendGestureMethod, new object[] { npcPlayer.animator.GetNetId(), ENetReliability.Reliable, targetPlayer.transportConnection, gesture });
                }
            }
            else
            {
                npcPlayer.animator.sendGesture(gesture, true);
            }
        }

        private async UniTask NotifyAllPlayersAboutNPCAsync(SteamPlayer npc)
        {
            if (npc == null || npc.player == null) return;

            // Небольшая задержка, чтобы Unity применил transform.rotation и другие изменения
            await UniTask.Yield(PlayerLoopTiming.FixedUpdate);

            foreach (var otherPlayer in Provider.clients)
            {
                // Отправляем информацию об NPC только реальным игрокам (не другим NPC)
                if (otherPlayer != null && otherPlayer != npc && otherPlayer.transportConnection != null && !NpcRegistry.IsNpc(otherPlayer.playerID.steamID))
                {
                    if (m_Config.DebugLogging) m_Logger.LogInformation($"DynamicNPC: Принудительная отправка PlayerConnected для {npc.playerID.playerName} игроку {otherPlayer.playerID.playerName}");
                    
                    SendPlayerConnected(npc, otherPlayer);
                    
                    // Синхронизируем начальное состояние (позиция, снаряжение)
                    var connections = new List<ITransportConnection> { otherPlayer.transportConnection };
                    npc.player.SendInitialPlayerState(connections);
                }
            }

            // Дополнительная задержка и повторный форс поворота
            // Увеличиваем до 1000мс, чтобы точно дождаться завершения загрузки NPC на клиенте
            await UniTask.Delay(1000);
            if (npc.player != null && m_NpcConfigs.TryGetValue(npc.playerID.steamID, out var config))
            {
                ApplyRotationForce(npc.player, config.Rotation);
            }
        }

        private void ApplyRotationForce(Player npcPlayer, float rotation)
        {
            if (npcPlayer == null || npcPlayer.look == null) return;

            try
            {
                var look = npcPlayer.look;
                var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                
                // 1. Устанавливаем yaw (горизонтальный поворот) через TeleportYaw
                // Этот метод устанавливает и _yaw, и transform.localRotation
                var teleportYawMethod = typeof(PlayerLook).GetMethod("TeleportYaw", flags);
                if (teleportYawMethod != null)
                {
                    teleportYawMethod.Invoke(look, new object[] { rotation });
                }
                else
                {
                    typeof(PlayerLook).GetField("_yaw", flags)?.SetValue(look, rotation);
                    npcPlayer.transform.localRotation = Quaternion.Euler(0f, rotation, 0f);
                }

                // 2. Устанавливаем pitch (вертикальный наклон головы) на горизонт (90 градусов в Unturned)
                typeof(PlayerLook).GetField("_pitch", flags)?.SetValue(look, 90f);
                
                // 3. Синхронизируем внутренние байты rot/angle
                look.updateLook();

                // 4. Принудительно рассылаем RPC SendLook всем клиентам (поворот головы)
                var sendLookField = typeof(PlayerLook).GetField("SendLook", BindingFlags.Static | BindingFlags.NonPublic);
                if (sendLookField != null)
                {
                    var sendLookMethod = (ClientInstanceMethod<byte, byte>)sendLookField.GetValue(null);
                    sendLookMethod.Invoke(look.GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), look.rot, look.angle);
                }

                // 5. Принудительно рассылаем RPC SendTeleport всем клиентам (позиция и поворот тела)
                var sendTeleportField = typeof(Player).GetField("SendTeleport", BindingFlags.Static | BindingFlags.NonPublic);
                if (sendTeleportField != null)
                {
                    var sendTeleportMethod = (ClientInstanceMethod<Vector3, byte>)sendTeleportField.GetValue(null);
                    byte byteAngle = MeasurementTool.angleToByte(rotation);
                    sendTeleportMethod.Invoke(npcPlayer.GetNetId(), ENetReliability.Reliable, Provider.GatherRemoteClientConnections(), npcPlayer.transform.position, byteAngle);
                }

                if (m_Config.DebugLogging) 
                    m_Logger.LogInformation($"DynamicNPC: Поворот {rotation} (byte: {MeasurementTool.angleToByte(rotation)}) принудительно синхронизирован для {npcPlayer.channel.owner.playerID.playerName}");
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, $"DynamicNPC: Ошибка при форсировании поворота для {npcPlayer.channel.owner.playerID.playerName}");
            }
        }

        private void SendPlayerConnected(SteamPlayer aboutPlayer, SteamPlayer forPlayer)
        {
            if (aboutPlayer == null || forPlayer == null || forPlayer.transportConnection == null) return;

            var writeConnectedMessage = typeof(Provider).GetMethod("WriteConnectedMessage", BindingFlags.Static | BindingFlags.NonPublic);
            if (writeConnectedMessage == null) return;

            try
            {
                NetMessages.SendMessageToClient(EClientMessage.PlayerConnected, ENetReliability.Reliable, forPlayer.transportConnection, (NetPakWriter writer) =>
                {
                    writeConnectedMessage.Invoke(null, new object[] { writer, aboutPlayer, forPlayer });
                });
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "DynamicNPC: Error in SendPlayerConnected");
            }
        }

        private SteamPending CreateSteamPending(ITransportConnection transportConnection, SteamPlayerID playerID, NPCConfig config)
        {
            var skinColor = ColorUtility.TryParseHtmlString(config.Appearance.SkinColor, out var sColor) ? sColor : UnityEngine.Color.white;
            var hairColor = ColorUtility.TryParseHtmlString(config.Appearance.HairColor, out var hColor) ? hColor : UnityEngine.Color.black;
            var beardColor = ColorUtility.TryParseHtmlString(config.Appearance.BeardColor, out var bColor) ? bColor : UnityEngine.Color.black;
            var markerColor = ColorUtility.TryParseHtmlString(config.Profile.MarkerColor, out var mColor) ? mColor : UnityEngine.Color.white;
            var skillset = Enum.TryParse<EPlayerSkillset>(config.Profile.Skillset, true, out var ss) ? ss : EPlayerSkillset.NONE;

            // Matching the 23-parameter constructor from SDG source
            var args = new object[]
            {
                transportConnection,
                playerID,
                true, // isPro (will be overwritten by assignedPro)
                config.Appearance.Face,
                config.Appearance.Hair,
                config.Appearance.Beard,
                skinColor,
                hairColor, // newColor (Hair color)
                markerColor, // markerColor
                beardColor, // beardColor
                config.Appearance.IsLeftHanded, // isLeftHanded
                0UL, // packageShirt (12)
                0UL, // packagePants (13)
                0UL, // packageHat (14)
                0UL, // packageBackpack (15)
                0UL, // packageVest (16)
                0UL, // packageMask (17)
                0UL, // packageGlasses (18)
                Array.Empty<ulong>(), // packageSkins (19)
                skillset, // (20)
                "English", // (21)
                CSteamID.Nil, // lobbyID (22)
                EClientPlatform.Windows // (23)
            };

            var steamPendingType = typeof(SteamPending);
            var constructors = steamPendingType.GetConstructors();
            
            foreach (var ctor in constructors)
            {
                var parameters = ctor.GetParameters();
                if (parameters.Length == args.Length)
                {
                    try
                    {
                        var pending = (SteamPending)ctor.Invoke(args);
                        
                        // Directly set item IDs bypassing Steam Inventory "package" lookup
                        pending.shirtItem = config.Clothing.Shirt;
                        pending.pantsItem = config.Clothing.Pants;
                        pending.hatItem = config.Clothing.Hat;
                        pending.backpackItem = config.Clothing.Backpack;
                        pending.vestItem = config.Clothing.Vest;
                        pending.maskItem = config.Clothing.Mask;
                        pending.glassesItem = config.Clothing.Glasses;
                        pending.skinItems = Array.Empty<int>();
                        pending.skinTags = Array.Empty<string>();
                        pending.skinDynamicProps = Array.Empty<string>();

                        // Apply Profile Name Color flags
                        if (config.Profile.NameColor.Equals("Pro", StringComparison.OrdinalIgnoreCase))
                        {
                            pending.assignedPro = true;
                            pending.assignedAdmin = false;
                        }
                        else if (config.Profile.NameColor.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                        {
                            pending.assignedPro = false;
                            pending.assignedAdmin = true;
                        }
                        else
                        {
                            pending.assignedPro = false;
                            pending.assignedAdmin = false;
                        }

                        m_Logger.LogInformation($"DynamicNPC: Одежда для {config.Id} установлена в SteamPending: Shirt={pending.shirtItem}, Pants={pending.pantsItem}");

                        // Ensure other flags are set for accept
                        pending.hasAuthentication = true;
                        pending.hasProof = true;
                        pending.hasGroup = true;

                        return pending;
                    }
                    catch (Exception ex) 
                    { 
                        m_Logger.LogDebug($"Failed to invoke constructor with {parameters.Length} params: {ex.Message}");
                        continue; 
                    }
                }
            }

            // Fallback for different parameter counts
            throw new Exception($"Could not find suitable constructor for SteamPending with {args.Length} parameters.");
        }

        private void SetPendingProperty(SteamPending pending, string propertyName, object value)
        {
            var prop = typeof(SteamPending).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(pending, value);
            }
        }

        private SteamPlayer CallAddPlayer(
            ITransportConnection transportConnection, NetId netId, SteamPlayerID playerID, Vector3 point, byte angle,
            bool isPro, bool isAdmin, int channel, byte face, byte hair, byte beard, Color skin, Color color,
            Color markerColor, Color beardColor, bool hand, int shirtItem, int pantsItem, int hatItem, int backpackItem,
            int vestItem, int maskItem, int glassesItem, int[] skinItems, string[] skinTags,
            string[] skinDynamicProps, EPlayerSkillset skillset, string language, CSteamID lobbyID,
            EClientPlatform clientPlatform)
        {
            var methods = typeof(Provider).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .Where(m => m.Name == "addPlayer").ToList();

            foreach (var method in methods)
            {
                var parameters = method.GetParameters();
                
                // Case 1: 30 parameters (includes beardColor)
                if (parameters.Length == 30)
                {
                    if (m_Config != null && m_Config.DebugLogging) m_Logger.LogInformation("DynamicNPC: Found addPlayer with 30 parameters (includes beardColor).");
                    object[] args = new object[] {
                        transportConnection, netId, playerID, point, angle, isPro, isAdmin, channel,
                        face, hair, beard, skin, color, markerColor, beardColor, // Fixed: use beardColor
                        hand, shirtItem, pantsItem, hatItem, backpackItem, vestItem, maskItem, glassesItem,
                        skinItems, skinTags, skinDynamicProps, skillset, language, lobbyID, clientPlatform
                    };
                    return (SteamPlayer)method.Invoke(null, args);
                }
                
                // Case 2: 29 parameters (no beardColor)
                if (parameters.Length == 29)
                {
                    if (m_Config != null && m_Config.DebugLogging) m_Logger.LogInformation("DynamicNPC: Found addPlayer with 29 parameters (no beardColor).");
                    object[] args = new object[] {
                        transportConnection, netId, playerID, point, angle, isPro, isAdmin, channel,
                        face, hair, beard, skin, color, markerColor,
                        hand, shirtItem, pantsItem, hatItem, backpackItem, vestItem, maskItem, glassesItem,
                        skinItems, skinTags, skinDynamicProps, skillset, language, lobbyID, clientPlatform
                    };
                    return (SteamPlayer)method.Invoke(null, args);
                }
            }

            throw new Exception("Could not find a matching Provider.addPlayer method signature.");
        }

        private CSteamID GetDeterministicId(string npcId)
        {
            // Простой детерминированный хэш для ID
            uint hash = 0;
            if (!string.IsNullOrEmpty(npcId))
            {
                foreach (char c in npcId)
                {
                    hash = hash * 31 + c;
                }
            }
            
            // Диапазон 2,000,000,000 - 3,000,000,000
            uint finalId = 2000000000 + (hash % 1000000000);
            return new CSteamID((ulong)finalId);
        }

        private async Task NPCProximityTask()
        {
            while (!m_IsDisposed)
            {
                await Task.Delay(250); // Проверка каждые 250мс
                await UniTask.SwitchToMainThread();

                if (m_Config == null || !m_Config.Interaction.EnableProximityHint)
                    continue;

                float distSq = m_Config.Interaction.InteractionDistance * m_Config.Interaction.InteractionDistance;

                foreach (var steamPlayer in Provider.clients)
                {
                    if (steamPlayer == null || steamPlayer.player == null) continue;
                    
                    var player = steamPlayer.player;
                    if (NpcSteamIds.Contains(player.channel.owner.playerID.steamID)) continue;

                    Player? nearestNpc = null;
                    float nearestDistSq = distSq;

                    foreach (var npcPlayer in m_NpcPlayers)
                    {
                        if (npcPlayer == null) continue;

                        float d = (player.transform.position - npcPlayer.transform.position).sqrMagnitude;
                        if (d < nearestDistSq)
                        {
                            nearestDistSq = d;
                            nearestNpc = npcPlayer;
                        }
                    }

                    if (nearestNpc != null)
                    {
                        // Показываем подсказку
                        if (m_StringLocalizer == null && m_PluginAccessor.Instance != null)
                        {
                            var plugin = m_PluginAccessor.Instance;
                            var translationFolder = System.IO.Path.Combine(plugin.WorkingDirectory, "Translations");
                            if (!System.IO.Directory.Exists(translationFolder))
                            {
                                System.IO.Directory.CreateDirectory(translationFolder);
                            }
                            m_StringLocalizer = m_StringLocalizerFactory.Create("translations", translationFolder);
                        }

                        string keyName = m_Config.Interaction.InteractionKey.ToUpper();
                        string hint;
                        
                        if (m_StringLocalizer != null)
                        {
                            var localizedHint = m_StringLocalizer["NPC_INTERACT_HINT"];
                            if (!localizedHint.ResourceNotFound && !string.IsNullOrEmpty(localizedHint.Value))
                            {
                                hint = string.Format(localizedHint.Value, keyName);
                            }
                            else
                            {
                                hint = $"Нажмите {keyName} чтобы поговорить с NPC";
                            }
                        }
                        else
                        {
                            hint = $"Нажмите {keyName} чтобы поговорить с NPC";
                        }
                        
                        player.ServerShowHint(hint, 0.5f);

                        // Проверяем нажатие клавиши взаимодействия
                        bool isKeyPressed = false;
                        if (player.input.keys != null)
                        {
                            // Базовые индексы Unturned (из PlayerInput.FixedUpdate):
                            // 0: Jump, 3: Crouch, 4: Prone, 5: Sprint, 6: Lean Left (Q), 7: Lean Right (E), 8: False (Interact)
                            
                            if (keyName == "E" || keyName == "LEANRIGHT")
                            {
                                // 7 - Lean Right (E). Проверяем и клавишу, и фактический наклон
                                isKeyPressed = (player.input.keys.Length > 7 && player.input.keys[7]) || 
                                             (player.animator != null && player.animator.lean > 0.01f);
                            }
                            else if (keyName == "Q" || keyName == "LEANLEFT")
                            {
                                // 6 - Lean Left (Q). Проверяем и клавишу, и фактический наклон
                                isKeyPressed = (player.input.keys.Length > 6 && player.input.keys[6]) || 
                                             (player.animator != null && player.animator.lean < -0.01f);
                            }
                            else if (keyName == "F" || keyName == "INTERACT")
                            {
                                // ВНИМАНИЕ: Unturned НЕ синхронизирует клавишу F (Interact) в массиве keys[].
                                // Она всегда false (индекс 8). Поэтому F работать не будет через этот метод.
                                isKeyPressed = player.input.keys.Length > 8 && player.input.keys[8];
                                
                                if (m_Config.DebugLogging && !isKeyPressed)
                                {
                                    // Одноразовое предупреждение в лог, если выбрана F
                                    // m_Logger.LogWarning("DynamicNPC: Клавиша F (INTERACT) не поддерживается для бесконтактного взаимодействия. Используйте E или Q.");
                                }
                            }
                            else if (int.TryParse(keyName, out int pluginKeyIndex))
                            {
                                // Поддержка Macro клавиш (плагин-клавиши)
                                // Они обычно начинаются после базовых (индекс 10+)
                                int realIndex = 10 + pluginKeyIndex;
                                if (player.input.keys.Length > realIndex)
                                {
                                    isKeyPressed = player.input.keys[realIndex];
                                }
                            }

                            // ОТЛАДКА: Логируем только если нажата ИМЕННО ТА клавиша, которую мы ждем (для проверки индексов)
                            if (m_Config.DebugLogging && isKeyPressed)
                            {
                                m_Logger.LogInformation($"DynamicNPC DEBUG: Key {keyName} interaction detected for {player.channel.owner.playerID.playerName}");
                            }
                        }

                        if (isKeyPressed)
                        {
                            if (m_Config.DebugLogging)
                                m_Logger.LogInformation($"DynamicNPC: Player {player.channel.owner.playerID.playerName} interact via {keyName}");

                            var steamId = player.channel.owner.playerID.steamID;
                            if (m_InteractionCooldowns.TryGetValue(steamId, out var lastInteract) && (DateTime.Now - lastInteract).TotalSeconds < m_Config.Interaction.InteractionCooldown)
                            {
                                continue;
                            }

                            var dialogueTarget = nearestNpc.GetComponent<DynamicNPCDialogueTargetComponent>();
                            if (dialogueTarget != null)
                            {
                                var dialogueAsset = dialogueTarget.FindStartingDialogueAsset();
                                if (dialogueAsset != null)
                                {
                                    m_Logger.LogInformation($"DynamicNPC: Opening dialogue via proximity for {player.channel.owner.playerID.playerName}");
                                    m_InteractionCooldowns[steamId] = DateTime.Now;
                                    OpenDialogueForPlayer(player, dialogueTarget, dialogueAsset);
                                }
                            }
                        }
                    }
                }
            }
        }

        private async Task PreventTimeoutTask()
        {
            var time = (int)Math.Floor(Provider.configData.Server.Timeout_Game_Seconds * 0.5f) * 1000;
            if (time <= 0) time = 10000;

            while (!m_IsDisposed)
            {
                await Task.Delay(time);
                await UniTask.SwitchToMainThread();

                foreach (var player in m_NpcPlayers.ToList())
                {
                    if (player == null || player.channel == null)
                    {
                        m_NpcPlayers.Remove(player);
                        continue;
                    }
                    player.channel.owner.timeLastPacketWasReceivedFromClient = Time.realtimeSinceStartup;
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (m_IsDisposed) return;
            m_IsDisposed = true;

            m_SpawnCts?.Cancel();
            m_SpawnCts?.Dispose();

            DamageTool.damagePlayerRequested -= OnDamagePlayerRequested;
            DamageTool.onPlayerAllowedToDamagePlayer -= OnPlayerAllowedToDamagePlayer;
            Provider.onEnemyConnected -= OnEnemyConnected;
            
            await UniTask.SwitchToMainThread();
            ClearAllNpcsFromServer();
        }

        public Player GetNpcBySteamId(CSteamID steamId)
        {
            return m_NpcPlayers.FirstOrDefault(x => x.channel.owner.playerID.steamID == steamId);
        }

        public NPCConfig GetConfigBySteamId(CSteamID steamId)
        {
            return m_NpcConfigs.TryGetValue(steamId, out var config) ? config : null;
        }
    }
}
