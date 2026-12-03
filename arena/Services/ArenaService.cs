using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Ioc;
using OpenMod.Core.Helpers;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace ArenaZone.Services
{
    [ServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class ArenaService : IArenaService, IDisposable
    {
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly ILogger<ArenaService> m_Logger;

        private GameObject? m_RunnerObject;
        private ArenaZoneRunner? m_Runner;

        private bool m_IsActive;
        private Vector3 m_Center;
        private float m_InitialRadius;
        private float m_CurrentRadius;
        private float m_TargetRadius;
        private float m_ShrinkDuration;
        private float m_StayDuration;
        private float m_ElapsedTime;
        private float m_StayElapsedTime;
        private float m_LastVisualUpdateTime;
        private float m_LastTickTime;
        private ArenaPhase m_Phase = ArenaPhase.Idle;

        public bool IsActive => m_IsActive;
        public Vector3 Center => m_Center;
        public float CurrentRadius => m_CurrentRadius;
        public float TargetRadius => m_TargetRadius;
        public ArenaPhase Phase => m_Phase;

        public ArenaService(
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            ILogger<ArenaService> logger)
        {
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_Logger = logger;

            InitializeRunner();
        }

        private void InitializeRunner()
        {
            AsyncHelper.RunSync(async () =>
            {
                await UniTask.SwitchToMainThread();
                m_RunnerObject = new GameObject("ArenaZoneRunner");
                UnityEngine.Object.DontDestroyOnLoad(m_RunnerObject);
                m_Runner = m_RunnerObject.AddComponent<ArenaZoneRunner>();
                m_Runner.Initialize(this);
            });
        }

        public void StartArena(Vector3 center, float initialRadius, float targetRadius, float shrinkDuration, float stayDuration)
        {
            if (m_IsActive)
            {
                StopArena();
            }

            m_Center = center;
            m_InitialRadius = initialRadius;
            m_CurrentRadius = initialRadius;
            m_TargetRadius = targetRadius;
            m_ShrinkDuration = Mathf.Max(1f, shrinkDuration);
            m_StayDuration = stayDuration;
            m_ElapsedTime = 0f;
            m_StayElapsedTime = 0f;
            m_LastVisualUpdateTime = 0f;
            m_LastTickTime = 0f;
            m_Phase = ArenaPhase.Shrinking;
            m_IsActive = true;

            SpawnZoneVisual(m_CurrentRadius);

            if (m_Configuration.GetValue<bool>("gameplay:broadcastInChat", true))
            {
                string msg = m_StringLocalizer["arena:event_started", new { Radius = initialRadius.ToString("F0") }];
                ChatManager.serverSendMessage(msg, Color.yellow, null, null, EChatMode.GLOBAL, null, true);
            }

            m_Logger.LogInformation("Arena started at {0} with radius {1} -> {2} over {3}s",
                center, initialRadius, targetRadius, shrinkDuration);
        }

        public void StopArena()
        {
            if (!m_IsActive) return;

            m_IsActive = false;
            m_Phase = ArenaPhase.Idle;

            ClearZoneVisual();

            if (m_Configuration.GetValue<bool>("gameplay:broadcastInChat", true))
            {
                string msg = m_StringLocalizer["arena:event_stopped"];
                ChatManager.serverSendMessage(msg, Color.green, null, null, EChatMode.GLOBAL, null, true);
            }

            m_Logger.LogInformation("Arena event stopped.");
        }

        public void Update()
        {
            if (!m_IsActive) return;

            float deltaTime = Time.deltaTime;
            m_ElapsedTime += deltaTime;

            // 1. Логика сужения зоны
            if (m_Phase == ArenaPhase.Shrinking)
            {
                float t = Mathf.Clamp01(m_ElapsedTime / m_ShrinkDuration);
                m_CurrentRadius = Mathf.Lerp(m_InitialRadius, m_TargetRadius, t);

                if (t >= 1f)
                {
                    m_Phase = ArenaPhase.Staying;
                    m_CurrentRadius = m_TargetRadius;

                    if (m_Configuration.GetValue<bool>("gameplay:broadcastInChat", true))
                    {
                        string msg = m_StringLocalizer["arena:zone_shrunk", new { Radius = m_TargetRadius.ToString("F0") }];
                        ChatManager.serverSendMessage(msg, new Color(1f, 0.5f, 0f), null, null, EChatMode.GLOBAL, null, true);
                    }
                }
            }
            else if (m_Phase == ArenaPhase.Staying && m_StayDuration > 0f)
            {
                m_StayElapsedTime += deltaTime;
                if (m_StayElapsedTime >= m_StayDuration)
                {
                    StopArena();
                    return;
                }
            }

            // 2. Обновление визуализации стены
            float visualInterval = m_Configuration.GetValue<float>("gameplay:visualUpdateInterval", 0.1f);
            bool shouldUpdateVisual = false;

            if (m_Phase == ArenaPhase.Shrinking)
            {
                if (Time.time - m_LastVisualUpdateTime >= visualInterval)
                {
                    shouldUpdateVisual = true;
                }
            }
            else if (m_Phase == ArenaPhase.Staying)
            {
                // В фазе удержания радиус не меняется; обновляем раз в 10 сек лишь для поддержания визуала
                if (Time.time - m_LastVisualUpdateTime >= 10f)
                {
                    shouldUpdateVisual = true;
                }
            }

            if (shouldUpdateVisual)
            {
                m_LastVisualUpdateTime = Time.time;
                SpawnZoneVisual(m_CurrentRadius);
            }

            // 3. Проверка игроков и нанесение урона вне зоны
            float tickInterval = m_Configuration.GetValue<float>("gameplay:tickInterval", 1f);
            if (Time.time - m_LastTickTime >= tickInterval)
            {
                m_LastTickTime = Time.time;
                CheckPlayersDamage();
            }
        }

        private void SpawnZoneVisual(float radius)
        {
            if (Thread.CurrentThread != ThreadUtil.gameThread)
            {
                AsyncHelper.RunSync(async () =>
                {
                    await UniTask.SwitchToMainThread();
                    SpawnZoneVisual(radius);
                });
                return;
            }

            ushort effectId = m_Configuration.GetValue<ushort>("effect:id", 35000);
            string guidStr = m_Configuration.GetValue<string>("effect:guid", "e39f826a93be46e38f0a6f8e77a28461");
            float height = m_Configuration.GetValue<float>("effect:height", 400f);
            float depth = m_Configuration.GetValue<float>("effect:undergroundDepth", 100f);
            float multiplier = m_Configuration.GetValue<float>("effect:meshScaleMultiplier", 1.0f);

            // Очищаем предыдущую стену
            ClearZoneVisual();

            // Ищем EffectAsset по GUID или ID
            EffectAsset? effectAsset = null;
            if (Guid.TryParse(guidStr, out Guid guid))
            {
                effectAsset = Assets.find(guid) as EffectAsset;
            }

            if (effectAsset == null && effectId != 0)
            {
                effectAsset = Assets.find(EAssetType.EFFECT, effectId) as EffectAsset;
            }

            if (effectAsset == null)
            {
                m_Logger.LogWarning("Arena effect asset not found! (ID: {0}, GUID: {1})", effectId, guidStr);
                return;
            }

            // Гарантируем, что Unturned не будет вращать эффект вокруг оси случайным углом
            typeof(EffectAsset).GetProperty("randomizeRotation")?.SetValue(effectAsset, false);

            // В ванильном коде Unturned (LevelManager.cs):
            // arenaCurrentArea.localScale = new Vector3(arenaCurrentRadius, 300f, arenaCurrentRadius)
            // Базовый меш ArenaArea уже имеет радиус 1 unit, поэтому масштаб равен в точности радиусу зоны!
            float visualScale = radius * multiplier;

            // Утапливаем позицию спавна под землю на 'depth' метров,
            // чтобы стена уходила вглубь ландшафта и не висела в воздухе над низинами и оврагами
            Vector3 spawnPosition = m_Center - new Vector3(0f, depth, 0f);

            TriggerEffectParameters parameters = new TriggerEffectParameters(effectAsset)
            {
                position = spawnPosition,
                scale = new Vector3(visualScale, height, visualScale),
                reliable = true,
                relevantDistance = 4096f
            };
            // По умолчанию TriggerEffectParameters поворачивает объект на 90 градусов (LookRotation(Vector3.up)).
            // Явно задаем Quaternion.identity, чтобы цилиндр стоял вертикально!
            parameters.SetRotation(Quaternion.identity);

            EffectManager.triggerEffect(parameters);
        }

        private void ClearZoneVisual()
        {
            if (Thread.CurrentThread != ThreadUtil.gameThread)
            {
                AsyncHelper.RunSync(async () =>
                {
                    await UniTask.SwitchToMainThread();
                    ClearZoneVisual();
                });
                return;
            }

            ushort effectId = m_Configuration.GetValue<ushort>("effect:id", 35000);
            string guidStr = m_Configuration.GetValue<string>("effect:guid", "e39f826a93be46e38f0a6f8e77a28461");

            if (Guid.TryParse(guidStr, out Guid guid))
            {
                EffectManager.ClearEffectByGuid_AllPlayers(guid);
            }

            if (effectId != 0)
            {
                EffectManager.ClearEffectByID_AllPlayers(effectId);
            }
        }

        private void CheckPlayersDamage()
        {
            byte damage = (byte)m_Configuration.GetValue<int>("gameplay:damagePerTick", 10);
            Vector2 zoneCenter2D = new Vector2(m_Center.x, m_Center.z);

            foreach (SteamPlayer client in Provider.clients)
            {
                Player player = client.player;
                if (player == null || player.life.isDead) continue;

                Vector2 playerPos2D = new Vector2(player.transform.position.x, player.transform.position.z);
                float distance = Vector2.Distance(playerPos2D, zoneCenter2D);

                if (distance > m_CurrentRadius)
                {
                    // Игрок находится вне безопасной зоны
                    player.life.askDamage(
                        damage,
                        Vector3.up,
                        EDeathCause.BREATH,
                        ELimb.SPINE,
                        CSteamID.Nil,
                        out _
                    );

                    string warning = m_StringLocalizer["arena:outside_warning"];
                    ChatManager.serverSendMessage(warning, Color.red, null, client, EChatMode.SAY, null, true);
                }
            }
        }

        public void Dispose()
        {
            StopArena();
            if (m_RunnerObject != null)
            {
                UnityEngine.Object.Destroy(m_RunnerObject);
            }
        }
    }

    public class ArenaZoneRunner : MonoBehaviour
    {
        private ArenaService? m_Service;

        public void Initialize(ArenaService service)
        {
            m_Service = service;
        }

        private void Update()
        {
            m_Service?.Update();
        }
    }
}
