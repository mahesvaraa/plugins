using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using YamlDotNet.Serialization;

namespace VendingMachineShop
{
    public class VendingItemConfig
    {
        public ushort ItemId { get; set; } = 13;
        public byte Amount { get; set; } = 1;
        public uint CostExp { get; set; } = 15;
    }

    public class VendingMachineConfig
    {
        public string Id { get; set; } = "vending_1";
        public string Coords { get; set; } = "0.0, 0.0, 0.0";
        public byte StorageWidth { get; set; } = 5;
        public byte StorageHeight { get; set; } = 5;
        public List<VendingItemConfig> Items { get; set; } = new List<VendingItemConfig>();

        [YamlIgnore]
        private Vector3? m_CachedPosition;

        public Vector3 GetPosition()
        {
            if (m_CachedPosition.HasValue)
            {
                return m_CachedPosition.Value;
            }

            if (string.IsNullOrWhiteSpace(Coords))
            {
                m_CachedPosition = Vector3.zero;
                return Vector3.zero;
            }

            var parts = Coords.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3 &&
                float.TryParse(parts[0].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                float.TryParse(parts[1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float y) &&
                float.TryParse(parts[2].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
            {
                m_CachedPosition = new Vector3(x, y, z);
                return m_CachedPosition.Value;
            }

            m_CachedPosition = Vector3.zero;
            return Vector3.zero;
        }

        public void InvalidateCache()
        {
            m_CachedPosition = null;
        }
    }

    public class VendingGlobalSettings
    {
        public bool AutoPowerMachines { get; set; } = true;
        public float GeneratorYOffset { get; set; } = -1.2f;
        public bool AutoDiscoverMachines { get; set; } = true;
    }

    public class VendingMessagesConfig
    {
        public string PurchaseSuccess { get; set; } = "Вы приобрели <color=yellow>{0}</color> за <color=green>{1} XP</color>!";
        public string NotEnoughExp { get; set; } = "<color=red>Недостаточно опыта!</color> Нужно: {0} XP, у вас: {1} XP.";
        public string CannotStoreInVending { get; set; } = "<color=red>Нельзя класть предметы в торговый автомат!</color>";
    }

    public class VendingPluginConfiguration
    {
        public VendingGlobalSettings Vending { get; set; } = new VendingGlobalSettings();

        // Шаблон товаров, которыми заполняются новые найденные автоматы
        public List<VendingItemConfig> DefaultTemplateItems { get; set; } = new List<VendingItemConfig>
        {
            new VendingItemConfig { ItemId = 13, Amount = 1, CostExp = 15 }, // Canned Beans
            new VendingItemConfig { ItemId = 77, Amount = 1, CostExp = 20 }, // Canned Tomato Soup
            new VendingItemConfig { ItemId = 79, Amount = 1, CostExp = 25 }, // Canned Tuna
            new VendingItemConfig { ItemId = 80, Amount = 1, CostExp = 10 }, // Canned Cola
            new VendingItemConfig { ItemId = 14, Amount = 1, CostExp = 15 }, // Bottled Water
            new VendingItemConfig { ItemId = 95, Amount = 1, CostExp = 30 }, // Bandage
            new VendingItemConfig { ItemId = 96, Amount = 1, CostExp = 40 }, // Splint
            new VendingItemConfig { ItemId = 98, Amount = 1, CostExp = 50 }  // Adrenaline
        };

        // Индивидуальные настройки для каждого автомата на карте
        public List<VendingMachineConfig> Machines { get; set; } = new List<VendingMachineConfig>();

        public VendingMessagesConfig Messages { get; set; } = new VendingMessagesConfig();
    }
}
