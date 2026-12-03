using System;

namespace BarricadeGun
{
    public class BarricadeGunConfiguration
    {
        /// <summary>
        /// Отключать ли обычный урон пули при попадании (чтобы не ломать создаваемые баррикады).
        /// </summary>
        public bool PreventBulletDamage { get; set; } = true;

        /// <summary>
        /// Игнорировать ли проверку клеймов/прав на строительство при спавне через пушку.
        /// </summary>
        public bool BypassClaimChecks { get; set; } = true;

        /// <summary>
        /// ID баррикады по умолчанию (365 - Sandbag).
        /// </summary>
        public ushort DefaultBarricadeId { get; set; } = 365;

        /// <summary>
        /// Небольшое смещение от поверхности вдоль нормали для предотвращения наложения коллайдеров.
        /// </summary>
        public float SurfaceOffset { get; set; } = 0.05f;
    }
}
