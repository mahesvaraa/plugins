#nullable enable
using SDG.Unturned;
using UnityEngine;
using OpenMod.Unturned.Players;

namespace UEssentialsOpenMod.Modules.Item.Components
{
    public class ItemFeaturesComponent : MonoBehaviour
    {
        public bool AutoRepair { get; set; }
        public bool AutoReload { get; set; }
        
        private UnturnedPlayer? m_Player;
        private UEssentialsConfiguration? m_Config;
        private ushort m_LastArrowId;

        public void Initialize(UnturnedPlayer player, UEssentialsConfiguration config)
        {
            m_Player = player;
            m_Config = config;
        }

        private void FixedUpdate()
        {
            if (m_Player == null || m_Config == null) return;

            var player = m_Player.Player;
            var equip = player.equipment;
            var itemInHandId = equip.itemID;

            if (itemInHandId == 0) return;

            if (AutoReload && equip.state.Length >= 18)
            {
                DoAutoReload(equip, itemInHandId);
            }

            if (AutoRepair)
            {
                DoAutoRepair(equip);
            }
        }

        private void DoAutoRepair(PlayerEquipment equip)
        {
            if (m_Config == null) return;

            if (equip.quality < m_Config.ItemFeatures.RepairPercentage)
            {
                equip.quality = 100;
                equip.sendUpdateQuality();
            }

            // This is for Barrel.
            if (equip.state.Length > 16 && equip.state[16] < m_Config.ItemFeatures.RepairPercentage)
            {
                equip.state[16] = 100;
                equip.sendUpdateState();
            }
        }

        private void DoAutoReload(PlayerEquipment equip, ushort itemId)
        {
            var ammo = equip.state[10];
            var ammoId = (ushort)(equip.state[8] | equip.state[9] << 8);

            if (ammo == 1 && IsBow(itemId))
            {
                m_LastArrowId = ammoId;
            }

            if (HasSingleBullet(itemId))
            {
                if (ammo == 1) return;

                if (IsBow(itemId))
                {
                    ammoId = m_LastArrowId == 0 ? (ushort)347 : m_LastArrowId;
                    equip.state[17] = 100; // Arrow durability
                }
                else if (itemId == 519 || itemId == 3517) // Lancer & Rocket Launcher
                {
                    ammoId = 520;
                }
                else if (itemId == 300) // Shadowstalker
                {
                    ammoId = 301;
                }

                equip.state[8] = (byte)(ammoId);
                equip.state[9] = (byte)(ammoId >> 8);
                equip.state[10] = 1;
                equip.sendUpdateState();
                return;
            }

            // Standard firearms
            if (ammo < 1)
            {
                equip.state[10] = 255; // Full magazine
                equip.sendUpdateState();
            }
        }

        private bool IsBow(ushort itemId)
        {
            var asset = Assets.find(EAssetType.ITEM, itemId);
            if (asset is ItemCaliberAsset caliberAsset && caliberAsset.calibers != null)
            {
                foreach (var caliber in caliberAsset.calibers)
                {
                    if (caliber == 346) return true; // Arrow caliber
                }
            }
            return false;
        }

        private bool HasSingleBullet(ushort itemId)
        {
            return IsBow(itemId) || itemId == 519 || itemId == 3517 || itemId == 300;
        }
    }
}
