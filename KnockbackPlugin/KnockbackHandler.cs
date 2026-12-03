using System;
using Microsoft.Extensions.Logging;
using SDG.Unturned;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace KnockbackPlugin
{
    public class KnockbackHandler : MonoBehaviour
    {
        private ILogger<KnockbackPlugin> m_Logger;
        private KnockbackConfig m_Config;
        private string m_ConfigPath;

        public void Initialize(ILogger<KnockbackPlugin> logger)
        {
            m_Logger = logger;
            
            // Загружаем конфигурацию
            LoadConfiguration();
            
            // Подписываемся на события урона
            DamageTool.damagePlayerRequested += OnDamageRequested;
            DamageTool.damageZombieRequested += OnZombieDamageRequested;
            
            m_Logger.LogInformation($"KnockbackHandler initialized with force: {m_Config.Force}, enabled: {m_Config.Enabled}");
        }

        private void LoadConfiguration()
        {
            try
            {
                m_ConfigPath = Path.Combine(Application.dataPath, "..", "WindSurf", "KnockbackPlugin", "config.yaml");
                
                if (File.Exists(m_ConfigPath))
                {
                    string yamlContent = File.ReadAllText(m_ConfigPath);
                    var deserializer = new DeserializerBuilder()
                        .WithNamingConvention(CamelCaseNamingConvention.Instance)
                        .Build();
                    
                    var configData = deserializer.Deserialize<Dictionary<string, object>>(yamlContent);
                    var knockbackData = configData["knockback"] as Dictionary<object, object>;
                    
                    m_Config = new KnockbackConfig
                    {
                        Force = Convert.ToSingle(knockbackData["force"]),
                        Radius = Convert.ToSingle(knockbackData["radius"]),
                        Enabled = Convert.ToBoolean(knockbackData["enabled"]),
                        RpgOnly = Convert.ToBoolean(knockbackData["rpg_only"]),
                        IgnoreAllies = Convert.ToBoolean(knockbackData["ignore_allies"])
                    };
                    
                    m_Logger.LogInformation("Configuration loaded successfully");
                }
                else
                {
                    m_Config = new KnockbackConfig(); // Значения по умолчанию
                    m_Logger.LogWarning($"Config file not found at {m_ConfigPath}, using defaults");
                }
            }
            catch (Exception ex)
            {
                m_Config = new KnockbackConfig(); // Значения по умолчанию при ошибке
                m_Logger.LogError($"Failed to load configuration: {ex.Message}");
            }
        }

        private void OnDestroy()
        {
            // Отписываемся от событий при уничтожении
            DamageTool.damagePlayerRequested -= OnDamageRequested;
            DamageTool.damageZombieRequested -= OnZombieDamageRequested;
        }

        private void OnDamageRequested(ref DamagePlayerParameters parameters, ref bool shouldAllow)
        {
            // Проверяем, включен ли плагин
            if (!m_Config.Enabled) return;
            
            // Проверяем, что это урон (любой)
            if (parameters.damage > 0f)
            {
                // Если включен режим только RPG, проверяем урон
                if (m_Config.RpgOnly && parameters.damage != 400f) return;
                
                m_Logger.LogDebug($"Player damage: {parameters.damage}, applying knockback");
                ApplyKnockbackToPlayer(parameters.player, parameters.direction, parameters.damage);
            }
        }

        private void OnZombieDamageRequested(ref DamageZombieParameters parameters, ref bool shouldAllow)
        {
            // Проверяем, включен ли плагин
            if (!m_Config.Enabled) return;
            
            // Проверяем, что это урон (любой)
            if (parameters.damage > 0f)
            {
                // Если включен режим только RPG, проверяем урон
                if (m_Config.RpgOnly && parameters.damage != 400f) return;
                
                m_Logger.LogDebug($"Zombie damage: {parameters.damage}, applying knockback");
                ApplyKnockbackToZombie(parameters.zombie, parameters.direction, parameters.damage);
            }
        }

        private void ApplyKnockbackToPlayer(Player player, Vector3 direction, float damage)
        {
            if (player == null || player.life.isDead) return;

            // Вычисляем силу отталкивания
            float knockbackForce = m_Config.Force * (damage / 400f); // Нормализуем относительно RPG урона
            
            // Применяем отталкивание с учетом поверхности
            ApplySurfaceAwareKnockback(player, direction, knockbackForce);
        }

        private void ApplyKnockbackToZombie(Zombie zombie, Vector3 direction, float damage)
        {
            if (zombie == null || zombie.isDead) return;

            // Вычисляем силу отталкивания
            float knockbackForce = m_Config.Force * (damage / 400f); // Нормализуем относительно RPG урона
            
            // Применяем отталкивание с учетом поверхности
            ApplySurfaceAwareKnockback(zombie, direction, knockbackForce);
        }

        
        private Vector3 GetTargetPosition(object target)
        {
            if (target is Player player)
            {
                return player.transform.position;
            }
            else if (target is Zombie zombie)
            {
                return zombie.transform.position;
            }
            
            return Vector3.zero;
        }

        private void ApplySurfaceAwareKnockback(object target, Vector3 direction, float force)
        {
            Vector3 targetPosition = GetTargetPosition(target);
            
            // Нормализуем направление
            direction.Normalize();
            
            // Вычисляем новую позицию с учетом силы - еще увеличенный множитель
            float distance = force * 0.1f; // Увеличил с 0.05f до 0.1f (еще в 2 раз сильнее)
            Vector3 newPosition = targetPosition + direction * distance;

            // Проверяем, не приведет ли новая позиция к прохождению сквозь стены
            if (!IsValidPosition(newPosition, targetPosition))
            {
                // Если позиция невалидна, пытаемся найти альтернативную траекторию
                Vector3 alternativeDirection = FindAlternativeDirection(targetPosition, direction);
                newPosition = targetPosition + alternativeDirection * distance;
                
                if (!IsValidPosition(newPosition, targetPosition))
                {
                    // Если и альтернативная позиция невалидна, не применяем отталкивание
                    return;
                }
            }

            // Применяем отталкивание
            if (target is Player player)
            {
                // Для игроков используем агрессивный подход
                if (!player.life.isDead)
                {
                    var rigidbody = player.GetComponent<Rigidbody>();
                    if (rigidbody == null)
                    {
                        rigidbody = player.gameObject.AddComponent<Rigidbody>();
                        rigidbody.mass = 50f; // Уменьшил массу для большего эффекта
                        rigidbody.drag = 0.5f; // Уменьшил сопротивление
                        rigidbody.angularDrag = 0.1f;
                        rigidbody.useGravity = true;
                        rigidbody.isKinematic = false;
                        rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
                    }
                    
                    // Применяем очень большую силу
                    Vector3 knockbackForce = direction * force * 2f; // Удвоил силу
                    knockbackForce.y += force * 0.5f; // Увеличил вертикальную компоненту
                    
                    rigidbody.AddForce(knockbackForce, ForceMode.Impulse);
                    
                    // Удаляем Rigidbody через чуть большее время
                    StartCoroutine(RemoveRigidbodyDelayed(rigidbody, 0.8f));
                    
                    m_Logger.LogDebug($"Applied AGGRESSIVE knockback to player: {knockbackForce}");
                }
            }
            else if (target is Zombie zombie)
            {
                // Для зомби также агрессивный подход
                if (!zombie.isDead)
                {
                    var rigidbody = zombie.GetComponent<Rigidbody>();
                    if (rigidbody == null)
                    {
                        rigidbody = zombie.gameObject.AddComponent<Rigidbody>();
                        rigidbody.mass = 30f; // Еще меньше масса
                        rigidbody.drag = 0.3f; // Еще меньше сопротивление
                        rigidbody.angularDrag = 0.1f;
                        rigidbody.useGravity = true;
                        rigidbody.isKinematic = false;
                    }
                    
                    // Применяем очень большую силу
                    Vector3 knockbackForce = direction * force * 2f; // Удвоил силу
                    knockbackForce.y += force * 0.5f; // Увеличил вертикальную компоненту
                    
                    rigidbody.AddForce(knockbackForce, ForceMode.Impulse);
                    
                    // Удаляем Rigidbody через большее время
                    StartCoroutine(RemoveRigidbodyDelayed(rigidbody, 0.6f));
                    
                    m_Logger.LogDebug($"Applied AGGRESSIVE knockback to zombie: {knockbackForce}");
                }
            }
        }

        private System.Collections.IEnumerator RemoveRigidbodyDelayed(Rigidbody rigidbody, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (rigidbody != null)
            {
                UnityEngine.Object.Destroy(rigidbody);
            }
        }

        private float GetGroundHeight(Vector3 position)
        {
            // Запускаем Raycast вниз чтобы найти землю
            Vector3 rayStart = position + Vector3.up * 10f; // Начинаем чуть выше
            Vector3 rayDirection = Vector3.down;
            
            // Используем более широкий слой для поиска земли
            int groundLayerMask = RayMasks.GROUND | RayMasks.STRUCTURE | RayMasks.BARRICADE | RayMasks.RESOURCE;
            
            if (Physics.Raycast(rayStart, rayDirection, out RaycastHit hit, 20f, groundLayerMask))
            {
                return hit.point.y;
            }
            
            // Если не нашли землю, возвращаем исходную высоту
            return position.y;
        }

        private bool IsValidPosition(Vector3 newPosition, Vector3 currentPosition)
        {
            // Проверяем, есть ли препятствия между текущей и новой позицией
            Vector3 direction = newPosition - currentPosition;
            float distance = direction.magnitude;
            
            if (distance < 0.1f) return true; // Слишком маленькое перемещение

            direction.Normalize();
            
            // Используем Raycast для проверки препятствий
            if (Physics.Raycast(currentPosition, direction, out RaycastHit hit, distance, RayMasks.BLOCK_COLLISION))
            {
                // Проверяем, что хит не находится слишком близко к началу (это может быть сама цель)
                if (hit.distance > 0.5f)
                {
                    return false; // Есть препятствие
                }
            }

            return true; // Препятствий нет
        }

        private Vector3 FindAlternativeDirection(Vector3 targetPosition, Vector3 originalDirection)
        {
            // Пробуем несколько альтернативных направлений
            float[] angles = { 45f, -45f, 90f, -90f, 135f, -135f };
            
            foreach (float angle in angles)
            {
                Vector3 rotatedDirection = Quaternion.Euler(0, angle, 0) * originalDirection;
                Vector3 testPosition = targetPosition + rotatedDirection * 2f; // Тест на короткое расстояние
                
                if (IsValidPosition(testPosition, targetPosition))
                {
                    return rotatedDirection;
                }
            }

            // Если не нашли подходящее направление, возвращаем исходное (оно будет отклонено позже)
            return originalDirection;
        }

        // Метод для настройки силы отталкивания (можно вызывать из команд или конфига)
        public void SetKnockbackForce(float force)
        {
            m_Config.Force = Mathf.Max(0, force);
            m_Logger.LogInformation($"Knockback force set to: {m_Config.Force}");
        }

        // Метод для настройки радиуса действия
        public void SetKnockbackRadius(float radius)
        {
            m_Config.Radius = Mathf.Max(1f, radius);
            m_Logger.LogInformation($"Knockback radius set to: {m_Config.Radius}");
        }

        // Метод для включения/выключения плагина
        public void SetEnabled(bool enabled)
        {
            m_Config.Enabled = enabled;
            m_Logger.LogInformation($"Knockback plugin {(enabled ? "enabled" : "disabled")}");
        }
    }

    public class KnockbackConfig
    {
        public float Force { get; set; } = 2500f;
        public float Radius { get; set; } = 12f;
        public bool Enabled { get; set; } = true;
        public bool RpgOnly { get; set; } = false;
        public bool IgnoreAllies { get; set; } = false;
    }
}
