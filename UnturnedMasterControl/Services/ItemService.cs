using System;
using System.Collections.Generic;
using System.Reflection;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnturnedMasterControl.Models;

namespace UnturnedMasterControl.Services
{
    [Service]
    public interface IItemService
    {
        void ApplySettings();
    }

    public class ItemService : IItemService
    {
        private readonly IConfigService _configService;

        public ItemService(IConfigService configService)
        {
            _configService = configService;
        }

        public void ApplySettings()
        {
            var settings = _configService.GetConfig<ItemSettings>("Item");
            
            var itemAssets = new List<ItemAsset>();
            Assets.find<ItemAsset>(itemAssets);

            foreach (var asset in itemAssets)
            {
                if (asset is ItemWeaponAsset weapon)
                {
                    weapon.range *= settings.RangeMultiplier;
                    weapon.barricadeDamage *= settings.DamageMultiplier;
                    weapon.structureDamage *= settings.DamageMultiplier;
                    weapon.vehicleDamage *= settings.DamageMultiplier;
                    weapon.resourceDamage *= settings.DamageMultiplier;
                    weapon.objectDamage *= settings.DamageMultiplier;
                    weapon.durability *= settings.DurabilityMultiplier;
                }

                if (asset is ItemMagazineAsset magazine)
                {
                    // Magazine capacity is often hard to change at runtime because it's used in many places
                    // but we can try to scale it if we find the right field
                }
            }
        }
    }
}
