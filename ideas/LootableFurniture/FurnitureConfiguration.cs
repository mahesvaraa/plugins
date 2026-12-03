using System;
using System.Collections.Generic;

namespace LootableFurniture
{
    public class FurnitureLootItem
    {
        public ushort ItemId { get; set; }
        public byte MinAmount { get; set; } = 1;
        public byte MaxAmount { get; set; } = 1;
        public float Chance { get; set; } = 0.5f;
        public byte MinQuality { get; set; } = 80;
        public byte MaxQuality { get; set; } = 100;
    }

    public class FurnitureProfileConfig
    {
        public string Name { get; set; } = "KitchenCabinet";

        // Ключевые слова в названии объекта карты (например "Cabinet", "Fridge", "Washer", "Dresser")
        public List<string> NameKeywords { get; set; } = new List<string>();

        // Либо точные Asset ID объектов карты
        public List<ushort> AssetIds { get; set; } = new List<ushort>();

        public byte StorageWidth { get; set; } = 4;
        public byte StorageHeight { get; set; } = 3;

        public float RespawnSeconds { get; set; } = 600f; // 10 минут

        public int MinLootCount { get; set; } = 1;
        public int MaxLootCount { get; set; } = 3;

        public List<FurnitureLootItem> LootTable { get; set; } = new List<FurnitureLootItem>();
    }

    public class FurniturePluginConfiguration
    {
        // Требовать ли отмычку обязательно в активных руках игрока (если false - достаточно в рюкзаке)
        public bool RequireLockpickInHands { get; set; } = true;

        // ID предметов, считающихся отмычками (по умолчанию 1353 - Stealy Wheely Automobiley / Car Lockpick)
        public List<ushort> LockpickItemIds { get; set; } = new List<ushort> { 1353 };

        // Базовый шанс сломать отмычку при взломе (0.2 = 20%)
        public float LockpickBreakChance { get; set; } = 0.20f;

        // Тратить ли отмычку при каждом успешном взломе
        public bool ConsumeLockpickOnSuccess { get; set; } = false;

        // Терять ли качество отмычки при взломе (если > 0, снижает качество на указанный процент)
        public byte DurabilityLossOnUse { get; set; } = 10;

        // Время до автоматического повторного закрытия и обновления лута (по умолчанию 600 сек)
        public float DefaultRespawnSeconds { get; set; } = 600f;

        // Сообщения игроку
        public string MessageLocked { get; set; } = "🔒 Этот шкаф заперт! Возьмите отмычку в руки для взлома.";
        public string MessageUnlockSuccess { get; set; } = "🔓 Замок успешно взломан!";
        public string MessageUnlockFail { get; set; } = "💥 Отмычка сломалась при попытке взлома!";
        public string MessageAlreadyLooted { get; set; } = "Этот объект уже взломан.";

        // Профили мебели (кухня, тумбочки, холодильники, стиралки, сейфы и т.д.)
        public List<FurnitureProfileConfig> Profiles { get; set; } = new List<FurnitureProfileConfig>();
    }
}
