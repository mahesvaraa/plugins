using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using UnityEngine;
using Random = UnityEngine.Random;

[assembly: PluginMetadata("RandomWeaponAttachments", Author = "danil", DisplayName = "RandomWeaponAttachments")]

namespace RandomWeaponAttachments
{
    public class RandomWeaponAttachmentsPlugin : OpenModUnturnedPlugin
    {
        private RandomWeaponAttachmentsConfiguration m_Configuration;
        private readonly ILogger<RandomWeaponAttachmentsPlugin> m_Logger;

        public RandomWeaponAttachmentsPlugin(
            ILogger<RandomWeaponAttachmentsPlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
        }

        protected override UniTask OnLoadAsync()
        {
            m_Configuration = Configuration.Get<RandomWeaponAttachmentsConfiguration>();
            ItemManager.onServerSpawningItemDrop += OnServerSpawningItemDrop;
            
            m_Logger.LogInformation("RandomWeaponAttachments loaded!");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            ItemManager.onServerSpawningItemDrop -= OnServerSpawningItemDrop;
            m_Logger.LogInformation("RandomWeaponAttachments unloaded!");
            return UniTask.CompletedTask;
        }

        private void OnServerSpawningItemDrop(Item item, ref Vector3 location, ref bool shouldAllow)
        {
            if (item == null || !shouldAllow)
                return;

            var weaponConfig = m_Configuration.Weapons.FirstOrDefault(w => w.Id == item.id);
            if (weaponConfig == null)
                return;

            var asset = Assets.find(EAssetType.ITEM, item.id);
            if (!(asset is ItemGunAsset gunAsset))
                return;

            // Get original state to preserve some values
            byte[] originalState = item.state;
            ushort originalSight = 0;
            ushort originalTactical = 0;
            ushort originalGrip = 0;
            ushort originalBarrel = 0;
            ushort originalMagazine = 0;
            byte ammo = gunAsset.ammoMax;

            if (originalState != null && originalState.Length >= 10)
            {
                originalSight = BitConverter.ToUInt16(originalState, 0);
                originalTactical = BitConverter.ToUInt16(originalState, 2);
                originalGrip = BitConverter.ToUInt16(originalState, 4);
                originalBarrel = BitConverter.ToUInt16(originalState, 6);
                originalMagazine = BitConverter.ToUInt16(originalState, 8);
                ammo = originalState[10];
            }

            // Randomly pick attachments
            ushort sight = GetRandomId(weaponConfig.Scopes, originalSight);
            ushort tactical = GetRandomId(weaponConfig.Tacticals, originalTactical);
            ushort grip = GetRandomId(weaponConfig.Grips, originalGrip);
            ushort barrel = GetRandomId(weaponConfig.Barrels, originalBarrel);
            ushort magazine = GetRandomId(weaponConfig.Magazines, originalMagazine);

            // Generate new state
            byte[] newState = gunAsset.getState(sight, tactical, grip, barrel, magazine, ammo);
            
            // Randomize durability (13-17)
            for (int i = 13; i <= 17; i++)
            {
                newState[i] = (byte)Random.Range(20, 101); // 20-100% durability
            }

            // Update the item's state
            item.state = newState;
            
            m_Logger.LogDebug($"Randomized attachments for {gunAsset.itemName} ({item.id}) at {location}");
        }

        private ushort GetRandomId(ushort[] ids, ushort originalId)
        {
            if (ids == null || ids.Length == 0)
                return originalId;

            // Roll for chance to have an attachment
            if (Random.value > m_Configuration.GlobalAttachmentChance)
            {
                return 0; // No attachment
            }
            
            return ids[Random.Range(0, ids.Length)];
        }
    }
}
