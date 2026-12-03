using System;
using System.Collections.Concurrent;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

[assembly: PluginMetadata("BarricadeGun", DisplayName = "Barricade Gun (GLOO Cannon)", Author = "Danil")]

namespace BarricadeGun
{
    public class BarricadeGunPlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<BarricadeGunPlugin> m_Logger;
        private readonly ConcurrentDictionary<CSteamID, ushort> m_ActivePlayers = new ConcurrentDictionary<CSteamID, ushort>();

        public BarricadeGunConfiguration Config { get; private set; }

        public BarricadeGunPlugin(
            ILogger<BarricadeGunPlugin> logger,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
            Config = configuration.Get<BarricadeGunConfiguration>() ?? new BarricadeGunConfiguration();
        }

        protected override UniTask OnLoadAsync()
        {
            m_Logger.LogInformation("BarricadeGun plugin is loading...");

            // Подписываемся на серверное событие попадания пуль
            UseableGun.onBulletHit += OnBulletHit;

            // Очищаем состояние при отключении игрока
            Provider.onEnemyDisconnected += OnPlayerDisconnected;

            m_Logger.LogInformation("BarricadeGun plugin loaded successfully! Bullet hit listener registered.");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            m_Logger.LogInformation("BarricadeGun plugin is unloading...");

            UseableGun.onBulletHit -= OnBulletHit;
            Provider.onEnemyDisconnected -= OnPlayerDisconnected;
            m_ActivePlayers.Clear();

            m_Logger.LogInformation("BarricadeGun plugin unloaded.");
            return UniTask.CompletedTask;
        }

        public void EnableForPlayer(CSteamID steamId, ushort barricadeId)
        {
            m_ActivePlayers[steamId] = barricadeId;
            m_Logger.LogInformation($"BarricadeGun activated for {steamId} with barricade ID {barricadeId}");
        }

        public bool DisableForPlayer(CSteamID steamId)
        {
            bool removed = m_ActivePlayers.TryRemove(steamId, out _);
            if (removed)
            {
                m_Logger.LogInformation($"BarricadeGun deactivated for {steamId}");
            }
            return removed;
        }

        public bool IsActive(CSteamID steamId, out ushort barricadeId)
        {
            return m_ActivePlayers.TryGetValue(steamId, out barricadeId);
        }

        private void OnPlayerDisconnected(SteamPlayer player)
        {
            if (player?.playerID?.steamID != null)
            {
                m_ActivePlayers.TryRemove(player.playerID.steamID, out _);
            }
        }

        /// <summary>
        /// Обработчик попадания пули. Вызывается на сервере для каждого попадания.
        /// </summary>
        private void OnBulletHit(UseableGun gun, BulletInfo bullet, InputInfo hit, ref bool shouldAllow)
        {
            try
            {
                if (gun == null || gun.player == null)
                    return;

                CSteamID steamId = gun.channel.owner.playerID.steamID;
                if (!m_ActivePlayers.TryGetValue(steamId, out ushort barricadeId))
                    return;

                // Находим ассет баррикады
                ItemAsset itemAsset = Assets.find(EAssetType.ITEM, barricadeId) as ItemAsset;
                if (itemAsset is not ItemBarricadeAsset barricadeAsset)
                {
                    m_Logger.LogWarning($"Barricade asset {barricadeId} not found or is not a barricade for player {steamId}.");
                    return;
                }

                // Отменяем стандартный урон оружия, если настроено
                // Это предотвращает разрушение создаваемых или уже существующих баррикад пулями
                if (Config.PreventBulletDamage)
                {
                    shouldAllow = false;
                }

                Player player = gun.player;
                Vector3 hitPoint = hit.point;
                Vector3 hitNormal = hit.normal;

                // Если нормаль нулевая (краевые случаи физики), используем направление обратное выстрелу
                if (hitNormal.sqrMagnitude < 0.001f)
                {
                    hitNormal = -hit.direction.normalized;
                    if (hitNormal.sqrMagnitude < 0.001f)
                    {
                        hitNormal = Vector3.up;
                    }
                }
                else
                {
                    hitNormal.Normalize();
                }

                // Вычисляем смещение от поверхности.
                // При попадании в ранее созданную баррикаду это смещение гарантирует,
                // что новая баррикада прикрепится к её внешней грани и не будет пересекаться коллайдером.
                float offset = barricadeAsset.offset > 0.001f ? barricadeAsset.offset : Config.SurfaceOffset;
                Vector3 spawnPoint = hitPoint + hitNormal * offset;

                // Вычисляем вращение в зависимости от поверхности (пол, стена, потолок или грань другой баррикады)
                float angleX;
                float angleY;
                float angleZ;

                if (hitNormal.y > 0.7f)
                {
                    // Горизонтальная поверхность сверху (пол или верхушка баррикады)
                    // Баррикада стоит вертикально лицом по направлению взгляда стреляющего
                    angleX = 0f;
                    angleY = player.look.yaw;
                    angleZ = 0f;
                }
                else
                {
                    // Вертикальная поверхность (стена, боковая грань баррикады) или потолок
                    // Ориентируем по нормали поверхности, точно так же как механика установки в игре
                    Vector3 euler = Quaternion.LookRotation(hitNormal).eulerAngles;
                    angleX = euler.x;
                    angleY = euler.y;
                    angleZ = euler.z;
                }

                // Получаем нативный Quaternion вращения баррикады Unturned
                Quaternion rotation = BarricadeManager.getRotation(barricadeAsset, angleX, angleY, angleZ);

                // Создаем объект баррикады
                Barricade barricade = new Barricade(barricadeAsset);

                ulong owner = steamId.m_SteamID;
                ulong group = player.quests.groupID.m_SteamID;

                // Для интерактивных баррикад (двери, сейфы, турели) прописываем владельца в стейт
                if (barricade.state != null && barricade.state.Length >= 16)
                {
                    BitConverter.GetBytes(owner).CopyTo(barricade.state, 0);
                    BitConverter.GetBytes(group).CopyTo(barricade.state, 8);
                }

                Transform spawnedBarricadeTransform = null;

                // Проверяем попадание в транспорт: баррикада должна прикрепиться к машине
                if (hit.transform != null && hit.transform.CompareTag("Vehicle"))
                {
                    spawnedBarricadeTransform = BarricadeManager.dropPlantedBarricade(
                        hit.transform, barricade, spawnPoint, rotation, owner, group);
                }
                else
                {
                    // Попадание в стену, землю, сооружение ИЛИ ранее построенную баррикаду!
                    if (Config.BypassClaimChecks)
                    {
                        // Прямой спавн и репликация без блокировки чужими клеймами
                        spawnedBarricadeTransform = BarricadeManager.dropNonPlantedBarricade(
                            barricade, spawnPoint, rotation, owner, group);
                    }
                    else
                    {
                        // Стандартный вызов с проверкой клеймов
                        spawnedBarricadeTransform = BarricadeManager.dropBarricade(
                            barricade, hit.transform, spawnPoint, angleX, angleY, angleZ, owner, group);

                        // Если не удалось из-за клейма, но пушка должна сработать — фоллбек
                        if (spawnedBarricadeTransform == null)
                        {
                            spawnedBarricadeTransform = BarricadeManager.dropNonPlantedBarricade(
                                barricade, spawnPoint, rotation, owner, group);
                        }
                    }
                }

                // Баррикада успешно создана и синхронизирована с клиентами
                // Дополнительных искусственных эффектов не требуем, чтобы не засорять обзор при быстрой стрельбе
            }
            catch (Exception ex)
            {
                m_Logger.LogError(ex, "Error occurred in BarricadeGun OnBulletHit handler.");
            }
        }
    }
}
