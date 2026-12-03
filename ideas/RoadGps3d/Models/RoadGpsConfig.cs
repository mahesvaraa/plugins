#nullable enable
using System;
using SDG.Unturned;

namespace RoadGps3D.Models
{
    public class RoadGpsConfig
    {
        public float SamplingStepMeters { get; set; } = 8.0f;
        public float IntersectionConnectRadius { get; set; } = 40.0f;
        public float IntersectionHeightTolerance { get; set; } = 8.0f;

        public float ArrivalRadius { get; set; } = 15.0f;
        public float OffRouteDistance { get; set; } = 35.0f;
        public float RerouteCooldownSeconds { get; set; } = 2.5f;

        public string RenderMode { get; set; } = "Wave";
        public int RenderIntervalMs { get; set; } = 140;
        public float HeightOffset { get; set; } = 0.65f;
        public float ScaleX { get; set; } = 1.0f;
        public float ScaleY { get; set; } = 1.0f;
        public float ScaleZ { get; set; } = 1.0f;

        // Числовые ID ванильных эффектов Unturned (приоритетны):
        // 125 - Souls (яркая неоновая сфера со шлейфом)
        // 128 - Ground Wave (расширяющееся неоновое кольцо по асфальту)
        public ushort RouteEffectId { get; set; } = 125;
        public ushort DestinationEffectId { get; set; } = 128;

        // Опциональные кастомные GUID
        public string RouteEffectGuid { get; set; } = "";
        public string DestinationEffectGuid { get; set; } = "";

        public Guid ParsedRouteEffectGuid =>
            Guid.TryParse(RouteEffectGuid, out var g) ? g : Guid.Empty;

        public Guid ParsedDestinationEffectGuid =>
            Guid.TryParse(DestinationEffectGuid, out var g) ? g : Guid.Empty;

        public EffectAsset? FindRouteEffectAsset()
        {
            // 1. Поиск по ID
            if (RouteEffectId != 0)
            {
                var asset = Assets.find(EAssetType.EFFECT, RouteEffectId) as EffectAsset;
                if (asset != null) return asset;
            }

            // 2. Поиск по GUID
            var g = ParsedRouteEffectGuid;
            if (g != Guid.Empty)
            {
                var asset = Assets.find<EffectAsset>(g);
                if (asset != null) return asset;
            }

            // 3. Гарантированный fallback
            return Assets.find(EAssetType.EFFECT, 125) as EffectAsset
                ?? Assets.find(EAssetType.EFFECT, 127) as EffectAsset
                ?? Assets.find<EffectAsset>(new Guid("c17b00f2a58646c8a9ea728f6d72e54e"));
        }

        public EffectAsset? FindDestinationEffectAsset()
        {
            // 1. Поиск по ID
            if (DestinationEffectId != 0)
            {
                var asset = Assets.find(EAssetType.EFFECT, DestinationEffectId) as EffectAsset;
                if (asset != null) return asset;
            }

            // 2. Поиск по GUID
            var g = ParsedDestinationEffectGuid;
            if (g != Guid.Empty)
            {
                var asset = Assets.find<EffectAsset>(g);
                if (asset != null) return asset;
            }

            // 3. Гарантированный fallback
            return Assets.find(EAssetType.EFFECT, 128) as EffectAsset
                ?? Assets.find(EAssetType.EFFECT, 125) as EffectAsset
                ?? Assets.find<EffectAsset>(new Guid("50872061be8e411ea28780fcb7aa7cef"));
        }
    }
}
