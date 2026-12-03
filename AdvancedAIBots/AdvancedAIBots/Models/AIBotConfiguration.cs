using System.Collections.Generic;

namespace AdvancedAIBots.Models
{
    /// <summary>
    /// Основная конфигурация плагина AdvancedAIBots
    /// </summary>
    public class AIBotConfiguration
    {
        /// <summary>
        /// Список профилей ботов (характеристики и внешний вид)
        /// </summary>
        public List<BotProfile> Profiles { get; set; } = new();

        /// <summary>
        /// Зоны автоматического спавна ботов на карте
        /// </summary>
        public List<SpawnZone> SpawnZones { get; set; } = new();

        /// <summary>
        /// Максимальное количество одновременно живых ботов на всем сервере
        /// </summary>
        public int MaxBots { get; set; } = 10;

        /// <summary>
        /// Включить расширенное логирование в консоль
        /// </summary>
        public bool DebugLogging { get; set; } = true;

        /// <summary>
        /// Смещение от земли при спавне для предотвращения проваливания
        /// </summary>
        public float GroundOffset { get; set; } = 0.05f;

        /// <summary>
        /// Скорость поворота головы/тела бота
        /// </summary>
        public float RotationSpeed { get; set; } = 180f;

        /// <summary>
        /// Радиус локального избегания препятствий и других ботов
        /// </summary>
        public float AvoidanceRadius { get; set; } = 1.8f;

        /// <summary>
        /// Сила локального избегания
        /// </summary>
        public float AvoidanceStrength { get; set; } = 2.5f;

        /// <summary>
        /// Дистанция луча для обнаружения препятствий перед ботом
        /// </summary>
        public float ObstacleRayDistance { get; set; } = 1.5f;
    }

    public enum BotPersonality
    {
        Normal,
        Aggressor,
        Rusher,
        Sniper,
        Coward,
        Bodyguard
    }

    /// <summary>
    /// Определение характеристик конкретного типа бота
    /// </summary>
    public class BotProfile
    {
        /// <summary>
        /// Характер бота (влияет на тактику в бою)
        /// </summary>
        public BotPersonality Personality { get; set; } = BotPersonality.Normal;

        /// <summary>
        /// Разрешить боту искать укрытия при низком здоровье
        /// </summary>
        public bool UseCoverSystem { get; set; } = true;

        /// <summary>
        /// Позволяет боту лутать предметы с земли
        /// </summary>
        public bool EnableScavenging { get; set; } = false;

        /// <summary>
        /// Радиус поиска упавших предметов для Scavenger
        /// </summary>
        public float ScavengeRadius { get; set; } = 20f;
        /// <summary>
        /// Уникальный идентификатор профиля (используется в SpawnZones)
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Имя бота, отображаемое в игре (если не скрыто)
        /// </summary>
        public string PlayerName { get; set; } = "AI Bot";

        /// <summary>
        /// Максимальное количество здоровья бота
        /// </summary>
        public float MaxHealth { get; set; } = 100f;

        /// <summary>
        /// Скорость передвижения (бега) бота
        /// </summary>
        public float MoveSpeed { get; set; } = 4f;

        /// <summary>
        /// Дистанция обнаружения игроков (в метрах)
        /// </summary>
        public float DetectionRange { get; set; } = 60f;

        /// <summary>
        /// Дистанция атаки (стрельбы)
        /// </summary>
        public float AttackRange { get; set; } = 50.0f;

        /// <summary>
        /// Урон (для зомби-ботов или если нет оружия)
        /// </summary>
        public float AttackDamage { get; set; } = 20f;

        /// <summary>
        /// Интервал между атаками (для зомби)
        /// </summary>
        public float AttackInterval { get; set; } = 1.0f;

        /// <summary>
        /// Дистанция, с которой бот считает точку пути достигнутой
        /// </summary>
        public float WaypointDistance { get; set; } = 1.5f;

        /// <summary>
        /// Интервал обновления пути (в секундах)
        /// </summary>
        public float PathUpdateInterval { get; set; } = 0.5f;

        /// <summary>
        /// Включить защиту от зомби (атаковать их, если они близко)
        /// </summary>
        public bool EnableZombieDefense { get; set; } = true;

        /// <summary>
        /// Радиус угрозы зомби (на каком расстоянии бот их замечает)
        /// </summary>
        public float ZombieThreatRadius { get; set; } = 25f;

        /// <summary>
        /// Множитель скорости при отходе от зомби
        /// </summary>
        public float ZombieRetreatSpeedMultiplier { get; set; } = 0.5f;

        /// <summary>
        /// Параметры оружия
        /// </summary>
        public WeaponConfig Weapon { get; set; } = new();

        /// <summary>
        /// Параметры тактики
        /// </summary>
        public TacticalConfig Tactical { get; set; } = new();

        /// <summary>
        /// Параметры преследования
        /// </summary>
        public ChaseParamsConfig ChaseParams { get; set; } = new();

        /// <summary>
        /// Параметры внешности (лицо, волосы)
        /// </summary>
        public AppearanceConfig Appearance { get; set; } = new();

        /// <summary>
        /// Параметры одежды (ID предметов)
        /// </summary>
        public ClothingConfig Clothing { get; set; } = new();

        /// <summary>
        /// Параметры рандомного лута
        /// </summary>
        public LootConfig Loot { get; set; } = new();

        /// <summary>
        /// Параметры лечения
        /// </summary>
        public HealingConfig Healing { get; set; } = new();
    }

    public class LootConfig
    {
        /// <summary>
        /// Количество случайных предметов для выдачи
        /// </summary>
        public int RandomItemsCount { get; set; } = 2;

        /// <summary>
        /// Список возможных предметов для рандомизации
        /// </summary>
        public List<ushort> PossibleItems { get; set; } = new();

        /// <summary>
        /// Размер инвентаря (Hands/Page 2)
        /// </summary>
        public InventorySizeConfig InventorySize { get; set; } = new() { Width = 10, Height = 10 };
    }

    public class InventorySizeConfig
    {
        public byte Width { get; set; } = 10;
        public byte Height { get; set; } = 10;
    }

    public class HealingConfig
    {
        /// <summary>
        /// Порог здоровья для начала лечения (0.0 - 1.0)
        /// </summary>
        public float HealthThreshold { get; set; } = 0.5f;

        /// <summary>
        /// Список ID медикаментов, которые бот может использовать
        /// </summary>
        public List<ushort> MedicalItems { get; set; } = new() { 15, 95, 394, 395 }; 
    }

    public class WeaponConfig
    {
        public ushort ItemID { get; set; }
        public ushort AmmoID { get; set; }
        public List<ushort> Attachments { get; set; } = new();
        public float DamageMultiplier { get; set; } = 1.0f;
    }

    public class TacticalConfig
    {
        public float StanceChangeChance { get; set; } = 0.5f;
        public string PreferredStance { get; set; } = "Random"; // Standing, Crouching, Prone, Random
        public int ShootingDelayMs { get; set; } = 500;
        public int ReactionTimeMs { get; set; } = 500;
        public float Accuracy { get; set; } = 0.9f;
    }

    public class ChaseParamsConfig
    {
        public float StopDistance { get; set; } = 10.0f;
        public float RetreatDistance { get; set; } = 5.0f;
        public float RetreatSpeedMultiplier { get; set; } = 0.5f;

        public float MeleeStopDistance { get; set; } = 2.2f;
        public float MeleeRetreatDistance { get; set; } = 1.5f;
        public float MeleeRetreatSpeedMultiplier { get; set; } = 0.8f;
        public float MeleeSprintDistance { get; set; } = 5.0f;
    }

    /// <summary>
    /// Определение зоны автоматического спавна
    /// </summary>
    public class SpawnZone
    {
        /// <summary>
        /// ID профиля бота, который будет спавниться в этой зоне
        /// </summary>
        public string ProfileId { get; set; } = string.Empty;

        /// <summary>
        /// Координаты центра зоны
        /// </summary>
        public PositionConfig Position { get; set; } = new();

        /// <summary>
        /// Максимальное количество одновременно живых ботов в этой зоне
        /// </summary>
        public int MaxBots { get; set; } = 5;

        /// <summary>
        /// Интервал между попытками спавна новых ботов (в секундах)
        /// </summary>
        public float SpawnInterval { get; set; } = 30f;

        /// <summary>
        /// Радиус разброса спавна вокруг центральной точки
        /// </summary>
        public float Radius { get; set; } = 20f;
    }

    public class PositionConfig
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float Rotation { get; set; }
    }

    public class AppearanceConfig
    {
        public int Face { get; set; } = -1;
        public int Hair { get; set; } = -1;
        public int Beard { get; set; } = -1;
        public string SkinColor { get; set; } = "#D3B39C";
        public string HairColor { get; set; } = "#2D2D2D";
        public string BeardColor { get; set; } = "#2D2D2D";
    }

    public class ClothingConfig
    {
        public ushort Shirt { get; set; }
        public ushort Pants { get; set; }
        public ushort Hat { get; set; }
        public ushort Backpack { get; set; }
        public ushort Vest { get; set; }
        public ushort Mask { get; set; }
        public ushort Glasses { get; set; }
    }
}
