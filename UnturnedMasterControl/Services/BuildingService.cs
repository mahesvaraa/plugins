using System;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedMasterControl.Models;
using UnturnedMasterControl.Services;

using System.Reflection;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface IBuildingService
    {
        void ApplySettings();
    }

    public class BuildingService : IBuildingService
    {
        private readonly IConfigService _configService;
        private static readonly FieldInfo BarricadeHealthField = typeof(ItemBarricadeAsset).GetField("_health", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo StructureHealthField = typeof(ItemStructureAsset).GetField("_health", BindingFlags.Instance | BindingFlags.NonPublic);

        public BuildingService(IConfigService configService)
        {
            _configService = configService;
        }

        public void ApplySettings()
        {
            var settings = _configService.GetConfig<BuildingSettings>("Building");
            
            var itemAssets = new System.Collections.Generic.List<ItemAsset>();
            Assets.find<ItemAsset>(itemAssets);

            foreach (var asset in itemAssets)
            {
                if (asset is ItemBarricadeAsset barricade)
                {
                    ushort newHealth = (ushort)(barricade.health * settings.BarricadeHealthMultiplier);
                    BarricadeHealthField?.SetValue(barricade, newHealth);
                }
                else if (asset is ItemStructureAsset structure)
                {
                    ushort newHealth = (ushort)(structure.health * settings.StructureHealthMultiplier);
                    StructureHealthField?.SetValue(structure, newHealth);
                }
            }
        }
    }
}
