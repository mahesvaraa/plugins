using System;

namespace HomingMissiles
{
    [Serializable]
    public class HomingMissilesConfiguration
    {
        // Оружие, выпускающее самонаводящиеся ракеты
        public ushort LauncherItemId { get; set; } = 519; // RPG-7

        // Мгновенно взрывать/уничтожать оригинальный снаряд при выстреле (бустерный старт)
        public bool ExplodeOriginalOnLaunch { get; set; } = true;

        // Параметры полёта ракеты
        public float FlightSpeed { get; set; } = 42.0f;
        public float TurnRate { get; set; } = 4.2f; // рад/сек (маневренность)
        public float LifeTime { get; set; } = 15.0f;
        public float MaxTargetRange { get; set; } = 150.0f;

        // Режим захвата цели: "AutoNearest" (ближайшая), "LockOnOnly" (только прицел), "Hybrid" (захват если есть, иначе ближайшая)
        public string TargetMode { get; set; } = "Hybrid";

        // Система обхода препятствий (Whiskers)
        public bool EnableObstacleAvoidance { get; set; } = true;
        public float SensorDistance { get; set; } = 16.0f;
        public float WhiskerAngle { get; set; } = 35.0f;
        public float AvoidanceWeight { get; set; } = 2.5f;

        // Визуальные эффекты шлейфа / трассера (отрисовка реальной траектории)
        public ushort TrailEffectId { get; set; } = 122; // ID дымного/огненного эффекта шлейфа ракеты (122 ванильный дым ракеты)
        public float TrailInterval { get; set; } = 0.05f; // Частота спавна эффекта в секундах
        public float TrailVisibleDistance { get; set; } = 256.0f;

        // Взрыв и урон
        public ushort ExplosionEffectId { get; set; } = 34; // ID эффекта взрыва ракеты
        public float ExplosionRadius { get; set; } = 10.0f;
        public float PlayerDamage { get; set; } = 200.0f;
        public float ZombieDamage { get; set; } = 500.0f;
        public float VehicleDamage { get; set; } = 1200.0f;
        public float BarricadeDamage { get; set; } = 1500.0f;
        public float StructureDamage { get; set; } = 1500.0f;

        // Система фиксации цели (Lock-On при удержании прицела)
        public bool EnableLockOn { get; set; } = true;
        public float LockOnTime { get; set; } = 1.0f; // Время удержания прицела для захвата
        public float LockRetentionTime { get; set; } = 6.0f; // Время удержания захвата после схода с прицела (сек)
        public float LockOnMaxDistance { get; set; } = 200.0f;
    }
}
