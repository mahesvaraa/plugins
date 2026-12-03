using System;
using System.Collections.Generic;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace HomingMissiles
{
    public class TargetLockData
    {
        public Transform Target;
        public float LockTimer;
        public bool IsLocked;
        public float RetentionTimer; // Время сохранения захвата после схода с прицела
    }

    public static class TargetLockManager
    {
        private static readonly Dictionary<ulong, TargetLockData> m_Locks = new Dictionary<ulong, TargetLockData>();
        
        // Звук бипа дальномера / турели в Unturned
        private static readonly AssetReference<EffectAsset> BeepEffectRef = new AssetReference<EffectAsset>("f515fcbe1b5241e39217b52317e68d72");

        public static Transform GetLockedTarget(ulong steamId)
        {
            if (m_Locks.TryGetValue(steamId, out var data) && data.IsLocked && data.Target != null)
            {
                if (IsTargetAlive(data.Target))
                {
                    m_Locks.Remove(steamId);
                    return data.Target;
                }
                m_Locks.Remove(steamId);
            }
            return null;
        }

        public static void Clear(ulong steamId)
        {
            m_Locks.Remove(steamId);
        }

        public static void UpdatePlayerLock(Player player, HomingMissilesConfiguration config)
        {
            if (!config.EnableLockOn || player == null || player.equipment == null) return;

            ulong steamId = player.channel.owner.playerID.steamID.m_SteamID;

            // Проверяем, держит ли игрок ракетницу
            if (player.equipment.asset == null || player.equipment.asset.id != config.LauncherItemId)
            {
                if (m_Locks.ContainsKey(steamId))
                {
                    m_Locks.Remove(steamId);
                }
                return;
            }

            Vector3 aimPos = player.look.aim.position;
            Vector3 aimDir = player.look.aim.forward;

            // Если цель уже зафиксирована — удерживаем её в памяти (Retention Time)
            if (m_Locks.TryGetValue(steamId, out var lockData) && lockData.IsLocked)
            {
                if (!IsTargetAlive(lockData.Target))
                {
                    player.ServerShowHint("<color=grey>[ЦЕЛЬ УНИЧТОЖЕНА]</color>", 1.5f);
                    m_Locks.Remove(steamId);
                    return;
                }

                // Проверяем, смотрит ли игрок всё ещё на эту цель
                Vector3 toTarget = GetTargetCenter(lockData.Target) - aimPos;
                float dist = toTarget.magnitude;
                float angle = Vector3.Angle(aimDir, toTarget);

                bool isStillAimingAtTarget = angle < 14f && dist <= config.LockOnMaxDistance &&
                                             !Physics.Raycast(aimPos, toTarget.normalized, dist - 0.2f, RayMasks.BLOCK_COLLISION);

                if (isStillAimingAtTarget)
                {
                    // Обновляем таймер удержания, пока игрок удерживает прицел на цели
                    lockData.RetentionTimer = config.LockRetentionTime;
                    player.ServerShowHint($"<color=red><b>[ЦЕЛЬ В ПРИЦЕЛЕ: {GetTargetName(lockData.Target)}]</b></color>", 0.35f);
                }
                else
                {
                    // Игрок отвел прицел / опустил оружие — работает таймер памяти ракеты
                    lockData.RetentionTimer -= Time.deltaTime;

                    if (lockData.RetentionTimer <= 0f)
                    {
                        player.ServerShowHint("<color=grey>[ЗАХВАТ СБРОШЕН]</color>", 1.5f);
                        m_Locks.Remove(steamId);
                        return;
                    }

                    player.ServerShowHint(
                        $"<color=red><b>[ЗАХВАЧЕНО: {GetTargetName(lockData.Target)} | ПАМЯТЬ: {lockData.RetentionTimer:F1}с]</b></color>",
                        0.35f
                    );
                }

                return;
            }

            // Если цель ещё не зафиксирована — ищем цель в конусе прицеливания (14 градусов)
            Transform bestTarget = null;
            string targetName = "ЦЕЛЬ";
            float bestAngle = 14f;

            // 1. Поиск ЗОМБИ в конусе
            if (ZombieManager.regions != null)
            {
                for (int r = 0; r < ZombieManager.regions.Length; r++)
                {
                    var region = ZombieManager.regions[r];
                    if (region?.zombies == null) continue;

                    for (int i = 0; i < region.zombies.Count; i++)
                    {
                        var z = region.zombies[i];
                        if (z == null || z.isDead) continue;

                        Vector3 toZombie = (z.transform.position + Vector3.up * 1.1f) - aimPos;
                        float dist = toZombie.magnitude;
                        if (dist > config.LockOnMaxDistance || dist < 1.5f) continue;

                        float angle = Vector3.Angle(aimDir, toZombie);
                        if (angle < bestAngle)
                        {
                            if (!Physics.Raycast(aimPos, toZombie.normalized, dist - 0.2f, RayMasks.BLOCK_COLLISION))
                            {
                                bestAngle = angle;
                                bestTarget = z.transform;
                                targetName = "ЗОМБИ";
                            }
                        }
                    }
                }
            }

            // 2. Поиск других ИГРОКОВ в конусе
            if (bestTarget == null && Provider.clients != null)
            {
                for (int i = 0; i < Provider.clients.Count; i++)
                {
                    var client = Provider.clients[i];
                    if (client?.player == null || client.player.life == null || client.player.life.isDead) continue;
                    if (client.player == player) continue;

                    Vector3 toPlayer = (client.player.transform.position + Vector3.up * 1.0f) - aimPos;
                    float dist = toPlayer.magnitude;
                    if (dist > config.LockOnMaxDistance || dist < 1.5f) continue;

                    float angle = Vector3.Angle(aimDir, toPlayer);
                    if (angle < bestAngle)
                    {
                        if (!Physics.Raycast(aimPos, toPlayer.normalized, dist - 0.2f, RayMasks.BLOCK_COLLISION))
                        {
                            bestAngle = angle;
                            bestTarget = client.player.transform;
                            targetName = $"ИГРОК: {client.player.channel.owner.playerID.characterName}";
                        }
                    }
                }
            }

            // 3. Поиск ТЕХНИКИ в конусе
            if (bestTarget == null && VehicleManager.vehicles != null)
            {
                for (int i = 0; i < VehicleManager.vehicles.Count; i++)
                {
                    var v = VehicleManager.vehicles[i];
                    if (v == null || v.isDead) continue;

                    Vector3 toVehicle = (v.transform.position + Vector3.up * 0.8f) - aimPos;
                    float dist = toVehicle.magnitude;
                    if (dist > config.LockOnMaxDistance || dist < 2.0f) continue;

                    float angle = Vector3.Angle(aimDir, toVehicle);
                    if (angle < bestAngle)
                    {
                        if (!Physics.Raycast(aimPos, toVehicle.normalized, dist - 0.2f, RayMasks.BLOCK_COLLISION))
                        {
                            bestAngle = angle;
                            bestTarget = v.transform;
                            targetName = $"ТЕХНИКА: {v.asset.vehicleName}";
                        }
                    }
                }
            }

            // Процесс накопления захвата цели
            if (bestTarget != null)
            {
                if (!m_Locks.TryGetValue(steamId, out var data))
                {
                    data = new TargetLockData { Target = bestTarget, LockTimer = 0f, IsLocked = false, RetentionTimer = 0f };
                    m_Locks[steamId] = data;
                }
                else if (data.Target != bestTarget)
                {
                    data.Target = bestTarget;
                    data.LockTimer = 0f;
                    data.IsLocked = false;
                    data.RetentionTimer = 0f;
                }

                data.LockTimer += Time.deltaTime;
                int percent = Mathf.Clamp((int)((data.LockTimer / config.LockOnTime) * 100f), 0, 100);

                player.ServerShowHint($"<color=yellow>[ЗАХВАТ {targetName}: {percent}%]</color>", 0.35f);

                if (data.LockTimer >= config.LockOnTime)
                {
                    data.IsLocked = true;
                    data.RetentionTimer = config.LockRetentionTime;

                    // Звуковой сигнал турели "пип"
                    PlayBeepSound(player);

                    // Уведомление об успешном захвате
                    player.ServerShowHint(
                        $"<color=red><b>[ЦЕЛЬ ЗАХВАЧЕНА: {targetName} | ПАМЯТЬ: {config.LockRetentionTime:F0}с]</b></color>",
                        2.5f
                    );
                }
            }
            else
            {
                // Если не было захвачено — сбрасываем попытку
                if (m_Locks.TryGetValue(steamId, out var data) && !data.IsLocked)
                {
                    m_Locks.Remove(steamId);
                }
            }
        }

        private static bool IsTargetAlive(Transform target)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return false;

            var zombie = target.GetComponent<Zombie>() ?? DamageTool.getZombie(target);
            if (zombie != null) return !zombie.isDead;

            var player = target.GetComponent<Player>() ?? DamageTool.getPlayer(target);
            if (player != null) return player.life != null && !player.life.isDead;

            var vehicle = target.GetComponent<InteractableVehicle>() ?? DamageTool.getVehicle(target);
            if (vehicle != null) return !vehicle.isDead;

            return true;
        }

        private static string GetTargetName(Transform target)
        {
            if (target == null) return "ЦЕЛЬ";

            var zombie = target.GetComponent<Zombie>() ?? DamageTool.getZombie(target);
            if (zombie != null) return "ЗОМБИ";

            var player = target.GetComponent<Player>() ?? DamageTool.getPlayer(target);
            if (player != null) return $"ИГРОК {player.channel.owner.playerID.characterName}";

            var vehicle = target.GetComponent<InteractableVehicle>() ?? DamageTool.getVehicle(target);
            if (vehicle != null) return $"ТЕХНИКА {vehicle.asset.vehicleName}";

            return "ЦЕЛЬ";
        }

        private static Vector3 GetTargetCenter(Transform target)
        {
            if (target == null) return Vector3.zero;

            var zombie = target.GetComponent<Zombie>() ?? DamageTool.getZombie(target);
            if (zombie != null) return zombie.transform.position + Vector3.up * 1.1f;

            var player = target.GetComponent<Player>() ?? DamageTool.getPlayer(target);
            if (player != null) return player.transform.position + Vector3.up * 1.0f;

            var vehicle = target.GetComponent<InteractableVehicle>() ?? DamageTool.getVehicle(target);
            if (vehicle != null) return vehicle.transform.position + Vector3.up * 0.8f;

            return target.position + Vector3.up * 0.5f;
        }

        private static void PlayBeepSound(Player player)
        {
            try
            {
                EffectAsset beepAsset = BeepEffectRef.Find();
                if (beepAsset != null)
                {
                    TriggerEffectParameters parameters = new TriggerEffectParameters(beepAsset);
                    parameters.position = player.transform.position;
                    parameters.relevantDistance = EffectManager.SMALL;
                    parameters.SetRelevantPlayer(player.channel.owner);
                    EffectManager.triggerEffect(parameters);
                }
            }
            catch
            {
                // Игнорируем ошибки воспроизведения
            }
        }
    }
}
