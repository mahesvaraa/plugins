#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OpenMod.API.Ioc;
using OpenMod.Core.Helpers;
using OpenMod.Unturned.Items;
using OpenMod.Unturned.Vehicles;
using SDG.Unturned;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Microsoft.Extensions.Logging;
using OpenMod.Extensions.Economy.Abstractions;
using OpenMod.Unturned.Users;
using UEssentialsOpenMod.Helpers;
using OpenMod.UnityEngine.Extensions;
using OpenMod.API.Permissions;

namespace UEssentialsOpenMod.Modules.Kit.Models
{
    public class Kit
    {
        public string Name { get; set; } = string.Empty;
        public uint Cooldown { get; set; }
        public decimal Cost { get; set; }
        public bool ResetCooldownWhenDie { get; set; }
        public string Permission { get; set; } = string.Empty;
        public List<AbstractKitItem> Items { get; set; } = new List<AbstractKitItem>();

        public Kit()
        {
            Items = new List<AbstractKitItem>();
        }

        public Kit(string name, uint cooldown, decimal cost, bool resetCooldownWhenDie) : this()
        {
            Name = name;
            Cooldown = cooldown;
            Cost = cost;
            ResetCooldownWhenDie = resetCooldownWhenDie;
        }
    }

    [JsonConverter(typeof(AbstractKitItemConverter))]
    public abstract class AbstractKitItem
    {
        public abstract UniTask GiveItem(UnturnedUser user);
        public abstract UniTask DropItem(UnturnedUser user, UnityEngine.Vector3 position);
    }

    public class KitItem : AbstractKitItem
    {
        public ushort Id { get; set; }
        public byte Durability { get; set; }
        public byte Amount { get; set; }

        public KitItem(ushort id, byte durability, byte amount)
        {
            Id = id;
            Durability = durability;
            Amount = amount;
        }

        public override UniTask GiveItem(UnturnedUser user)
        {
            user.Player.Player.inventory.tryAddItem(new SDG.Unturned.Item(Id, Amount, Durability), true);
            return UniTask.CompletedTask;
        }

        public override UniTask DropItem(UnturnedUser user, UnityEngine.Vector3 position)
        {
            for (int i = 0; i < Amount; i++)
            {
                ItemManager.dropItem(new SDG.Unturned.Item(Id, 1, Durability), position, false, true, true);
            }
            return UniTask.CompletedTask;
        }
    }

    public class KitItemExperience : AbstractKitItem
    {
        public uint Experience { get; set; }

        public KitItemExperience(uint experience)
        {
            Experience = experience;
        }

        public override UniTask GiveItem(UnturnedUser user)
        {
            user.Player.Player.skills.askAward(Experience);
            return UniTask.CompletedTask;
        }

        public override UniTask DropItem(UnturnedUser user, UnityEngine.Vector3 position)
        {
            // Experience cannot be dropped, so we give it to the user
            return GiveItem(user);
        }
    }

    public class KitItemMagazine : KitItem
    {
        public byte Ammo { get; set; }

        public KitItemMagazine(ushort id, byte durability, byte amount, byte ammo) : base(id, durability, amount)
        {
            Ammo = ammo;
        }

        public override UniTask GiveItem(UnturnedUser user)
        {
            var item = new SDG.Unturned.Item(Id, Amount, Durability);
            if (Assets.find(EAssetType.ITEM, Id) is ItemMagazineAsset magazineAsset)
            {
                item.state = new byte[] { Ammo };
            }
            user.Player.Player.inventory.tryAddItem(item, true);
            return UniTask.CompletedTask;
        }

        public override UniTask DropItem(UnturnedUser user, UnityEngine.Vector3 position)
        {
            for (int i = 0; i < Amount; i++)
            {
                var item = new SDG.Unturned.Item(Id, 1, Durability);
                if (Assets.find(EAssetType.ITEM, Id) is ItemMagazineAsset magazineAsset)
                {
                    item.state = new byte[] { Ammo };
                }
                ItemManager.dropItem(item, position, false, true, true);
            }
            return UniTask.CompletedTask;
        }
    }

    public class KitItemMoney : AbstractKitItem
    {
        public decimal Money { get; set; }

        public KitItemMoney(decimal money)
        {
            Money = money;
        }

        public override async UniTask GiveItem(UnturnedUser user)
        {
            var economyProvider = Service.GetService<IEconomyProvider>();
            if (economyProvider != null)
            {
                await economyProvider.UpdateBalanceAsync(user.Id, user.Type, Money, "Kit");
            }
            else
            {
                // Log a warning if no economy provider is found
                Service.GetService<ILogger<UEssentialsOpenModPlugin>>()?.LogWarning($"No economy provider found to give money to {user.DisplayName}.");
            }
        }

        public override UniTask DropItem(UnturnedUser user, UnityEngine.Vector3 position)
        {
            // Money cannot be dropped, so we give it to the user
            return GiveItem(user);
        }
    }

    public class KitItemVehicle : AbstractKitItem
    {
        public ushort VehicleId { get; set; }

        public KitItemVehicle(ushort vehicleId)
        {
            VehicleId = vehicleId;
        }

        public override UniTask GiveItem(UnturnedUser user)
        {
            var vehicleAsset = Assets.find(EAssetType.VEHICLE, VehicleId) as VehicleAsset;
            if (vehicleAsset != null)
            {
                VehicleManager.spawnVehicleV2(VehicleId, user.Player.Transform.Position.ToUnityVector(), UnityEngine.Quaternion.identity);
            }
            return UniTask.CompletedTask;
        }

        public override UniTask DropItem(UnturnedUser user, UnityEngine.Vector3 position)
        {
            // Vehicles are spawned at position
            var vehicleAsset = Assets.find(EAssetType.VEHICLE, VehicleId) as VehicleAsset;
            if (vehicleAsset != null)
            {
                VehicleManager.spawnVehicleV2(VehicleId, position, UnityEngine.Quaternion.identity);
            }
            return UniTask.CompletedTask;
        }
    }

    public enum KitClothingType
    {
        Backpack,
        Glasses,
        Hat,
        Mask,
        Pants,
        Shirt,
        Vest
    }

    public class KitClothing : AbstractKitItem
    {
        public ushort Id { get; set; }
        public byte Quality { get; set; }
        public KitClothingType Type { get; set; }

        public KitClothing(ushort id, byte quality, KitClothingType type)
        {
            Id = id;
            Quality = quality;
            Type = type;
        }

        public override UniTask GiveItem(UnturnedUser user)
        {
            var unturnedPlayer = user.Player.Player;
            switch (Type)
            {
                case KitClothingType.Backpack:
                    unturnedPlayer.clothing.askWearBackpack(Id, Quality, new byte[0], true);
                    break;
                case KitClothingType.Glasses:
                    unturnedPlayer.clothing.askWearGlasses(Id, Quality, new byte[0], true);
                    break;
                case KitClothingType.Hat:
                    unturnedPlayer.clothing.askWearHat(Id, Quality, new byte[0], true);
                    break;
                case KitClothingType.Mask:
                    unturnedPlayer.clothing.askWearMask(Id, Quality, new byte[0], true);
                    break;
                case KitClothingType.Pants:
                    unturnedPlayer.clothing.askWearPants(Id, Quality, new byte[0], true);
                    break;
                case KitClothingType.Shirt:
                    unturnedPlayer.clothing.askWearShirt(Id, Quality, new byte[0], true);
                    break;
                case KitClothingType.Vest:
                    unturnedPlayer.clothing.askWearVest(Id, Quality, new byte[0], true);
                    break;
            }
            return UniTask.CompletedTask;
        }

        public override UniTask DropItem(UnturnedUser user, UnityEngine.Vector3 position)
        {
            ItemManager.dropItem(new SDG.Unturned.Item(Id, 1, Quality), position, false, true, true);
            return UniTask.CompletedTask;
        }
    }

    public class KitItemWeapon : KitItem
    {
        public byte? Ammo { get; set; }
        public EFiremode? Firemode { get; set; }
        public Attachment? Barrel { get; set; }
        public Attachment? Sight { get; set; }
        public Attachment? Tactical { get; set; }
        public Attachment? Grip { get; set; }
        public Attachment? Magazine { get; set; }

        public KitItemWeapon(ushort id, byte durability, byte amount, byte? ammo, EFiremode? firemode) : base(id, durability, amount)
        {
            Ammo = ammo;
            Firemode = firemode;
        }

        public override UniTask GiveItem(UnturnedUser user)
        {
            var item = new SDG.Unturned.Item(Id, Amount, Durability);
            var asset = Assets.find(EAssetType.ITEM, Id);
            
            if (asset is ItemGunAsset gunAsset)
            {
                byte ammo = Ammo ?? gunAsset.ammoMax;
                EFiremode firemode = Firemode ?? (gunAsset.hasAuto ? EFiremode.AUTO : (gunAsset.hasSemi ? EFiremode.SEMI : EFiremode.SAFETY));
                
                // Manually build state if getState(6 args) is not available
                byte[] state = new byte[18] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 100, 100, 100, 100, 100 };
                byte[] sightBytes = BitConverter.GetBytes(Sight?.Id ?? 0);
                byte[] tacticalBytes = BitConverter.GetBytes(Tactical?.Id ?? 0);
                byte[] gripBytes = BitConverter.GetBytes(Grip?.Id ?? 0);
                byte[] barrelBytes = BitConverter.GetBytes(Barrel?.Id ?? 0);
                byte[] magazineBytes = BitConverter.GetBytes(Magazine?.Id ?? 0);

                state[0] = sightBytes[0];
                state[1] = sightBytes[1];
                state[2] = tacticalBytes[0];
                state[3] = tacticalBytes[1];
                state[4] = gripBytes[0];
                state[5] = gripBytes[1];
                state[6] = barrelBytes[0];
                state[7] = barrelBytes[1];
                state[8] = magazineBytes[0];
                state[9] = magazineBytes[1];
                state[10] = ammo;
                state[11] = (byte)firemode;

                item.state = state;
            }
            else if (asset is ItemWeaponAsset weaponAsset)
            {
                // For other weapon types (e.g. melee), just use default state or simplified logic
                item.state = weaponAsset.getState();
            }

            user.Player.Player.inventory.tryAddItem(item, true);

            // Add attachments if they were intended to be separate (matching original logic)
            if (Barrel != null) user.Player.Player.inventory.tryAddItem(new SDG.Unturned.Item(Barrel.Id, 1, Barrel.Durability), true);
            if (Sight != null) user.Player.Player.inventory.tryAddItem(new SDG.Unturned.Item(Sight.Id, 1, Sight.Durability), true);
            if (Tactical != null) user.Player.Player.inventory.tryAddItem(new SDG.Unturned.Item(Tactical.Id, 1, Tactical.Durability), true);
            if (Grip != null) user.Player.Player.inventory.tryAddItem(new SDG.Unturned.Item(Grip.Id, 1, Grip.Durability), true);
            if (Magazine != null) user.Player.Player.inventory.tryAddItem(new SDG.Unturned.Item(Magazine.Id, 1, Magazine.Durability), true);

            return UniTask.CompletedTask;
        }

        public override UniTask DropItem(UnturnedUser user, UnityEngine.Vector3 position)
        {
            var item = new SDG.Unturned.Item(Id, Amount, Durability);
            var asset = Assets.find(EAssetType.ITEM, Id);

            if (asset is ItemGunAsset gunAsset)
            {
                byte ammo = Ammo ?? gunAsset.ammoMax;
                EFiremode firemode = Firemode ?? (gunAsset.hasAuto ? EFiremode.AUTO : (gunAsset.hasSemi ? EFiremode.SEMI : EFiremode.SAFETY));

                byte[] state = new byte[18] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 100, 100, 100, 100, 100 };
                byte[] sightBytes = BitConverter.GetBytes(Sight?.Id ?? 0);
                byte[] tacticalBytes = BitConverter.GetBytes(Tactical?.Id ?? 0);
                byte[] gripBytes = BitConverter.GetBytes(Grip?.Id ?? 0);
                byte[] barrelBytes = BitConverter.GetBytes(Barrel?.Id ?? 0);
                byte[] magazineBytes = BitConverter.GetBytes(Magazine?.Id ?? 0);

                state[0] = sightBytes[0];
                state[1] = sightBytes[1];
                state[2] = tacticalBytes[0];
                state[3] = tacticalBytes[1];
                state[4] = gripBytes[0];
                state[5] = gripBytes[1];
                state[6] = barrelBytes[0];
                state[7] = barrelBytes[1];
                state[8] = magazineBytes[0];
                state[9] = magazineBytes[1];
                state[10] = ammo;
                state[11] = (byte)firemode;

                item.state = state;
            }
            else if (asset is ItemWeaponAsset weaponAsset)
            {
                item.state = weaponAsset.getState();
            }

            ItemManager.dropItem(item, position, false, true, true);

            if (Barrel != null) ItemManager.dropItem(new SDG.Unturned.Item(Barrel.Id, 1, Barrel.Durability), position, false, true, true);
            if (Sight != null) ItemManager.dropItem(new SDG.Unturned.Item(Sight.Id, 1, Sight.Durability), position, false, true, true);
            if (Tactical != null) ItemManager.dropItem(new SDG.Unturned.Item(Tactical.Id, 1, Tactical.Durability), position, false, true, true);
            if (Grip != null) ItemManager.dropItem(new SDG.Unturned.Item(Grip.Id, 1, Grip.Durability), position, false, true, true);
            if (Magazine != null) ItemManager.dropItem(new SDG.Unturned.Item(Magazine.Id, 1, Magazine.Durability), position, false, true, true);

            return UniTask.CompletedTask;
        }
    }

    public class Attachment
    {
        public ushort Id { get; set; }
        public byte Durability { get; set; }

        public Attachment(ushort id, byte durability)
        {
            Id = id;
            Durability = durability;
        }
    }

    public class AbstractKitItemConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return typeof(AbstractKitItem).IsAssignableFrom(objectType);
        }

        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;

            JObject itemObj = JObject.Load(reader);
            const StringComparison strCmp = StringComparison.InvariantCultureIgnoreCase;

            if (itemObj.TryGetValue("money", strCmp, out var moneyToken))
            {
                return new KitItemMoney(moneyToken.Value<decimal>());
            }

            if (itemObj.TryGetValue("xp", strCmp, out var expToken))
            {
                return new KitItemExperience(expToken.Value<uint>());
            }

            if (itemObj.TryGetValue("vehicle", strCmp, out var vehicleIdToken))
            {
                return new KitItemVehicle(vehicleIdToken.Value<ushort>());
            }

            if (itemObj.TryGetValue("clothingType", strCmp, out var clothingTypeToken))
            {
                var clothingId = itemObj.TryGetValue("id", strCmp, out var idToken) ? idToken.Value<ushort>() : (ushort)0;
                var quality = itemObj.TryGetValue("Quality", strCmp, out var qualityToken) ? qualityToken.Value<byte>() : (byte)100;
                if (Enum.TryParse(clothingTypeToken.Value<string>(), true, out KitClothingType type))
                {
                    return new KitClothing(clothingId, quality, type);
                }
            }

            if (!itemObj.TryGetValue("id", strCmp, out var itemIdToken))
            {
                return null;
            }

            var itemId = itemIdToken.Value<ushort>();
            var itemAsset = Assets.find(EAssetType.ITEM, itemId);

            itemObj.TryGetValue("Durability", strCmp, out var tokKitItemDurability);
            itemObj.TryGetValue("Amount", strCmp, out var tokKitItemAmount);
            itemObj.TryGetValue("Ammo", strCmp, out var tokAmmo);

            var kitItemAmount = tokKitItemAmount?.Value<byte>() ?? 1;
            var kitItemDurability = tokKitItemDurability?.Value<byte>() ?? 100;

            if (itemAsset is ItemGunAsset)
            {
                EFiremode? fireMode = null;
                if (itemObj.TryGetValue("FireMode", strCmp, out var tokFireMode))
                {
                    if (Enum.TryParse(tokFireMode.Value<string>(), true, out EFiremode parsedFiremode))
                    {
                        fireMode = parsedFiremode;
                    }
                }

                var weaponItem = new KitItemWeapon(itemId,
                    kitItemDurability,
                    kitItemAmount,
                    tokAmmo?.Value<byte>() ?? null,
                    fireMode
                )
                {
                    Barrel = itemObj.TryGetValue("Barrel", strCmp, out var tokBarrel) ? tokBarrel.ToObject<Attachment>() : null,
                    Sight = itemObj.TryGetValue("Sight", strCmp, out var tokSight) ? tokSight.ToObject<Attachment>() : null,
                    Tactical = itemObj.TryGetValue("Tactical", strCmp, out var tokTactical) ? tokTactical.ToObject<Attachment>() : null,
                    Grip = itemObj.TryGetValue("Grip", strCmp, out var tokGrip) ? tokGrip.ToObject<Attachment>() : null,
                    Magazine = itemObj.TryGetValue("Magazine", strCmp, out var tokMagazine) ? tokMagazine.ToObject<Attachment>() : null
                };
                return weaponItem;
            }

            if (itemAsset is ItemMagazineAsset || itemAsset is ItemSupplyAsset)
            {
                var magazineAmmo = tokAmmo?.Value<byte>() ?? (itemAsset is ItemAsset ia ? ia.amount : (byte)0);
                return new KitItemMagazine(itemId, kitItemDurability, kitItemAmount, magazineAmmo);
            }

            return new KitItem(itemId, kitItemDurability, kitItemAmount);
        }

        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            JObject jo = new JObject();
            Type type = value.GetType();

            if (value is KitItemMoney moneyItem)
            {
                jo.Add("money", moneyItem.Money);
            }
            else if (value is KitItemExperience expItem)
            {
                jo.Add("xp", expItem.Experience);
            }
            else if (value is KitItemVehicle vehicleItem)
            {
                jo.Add("vehicle", vehicleItem.VehicleId);
            }
            else if (value is KitClothing clothingItem)
            {
                jo.Add("id", clothingItem.Id);
                jo.Add("Quality", clothingItem.Quality);
                jo.Add("clothingType", clothingItem.Type.ToString());
            }
            else if (value is KitItem kitItem)
            {
                jo.Add("id", kitItem.Id);
                jo.Add("Durability", kitItem.Durability);
                jo.Add("Amount", kitItem.Amount);

                if (value is KitItemMagazine magItem)
                {
                    jo.Add("Ammo", magItem.Ammo);
                }
                else if (value is KitItemWeapon weaponItem)
                {
                    if (weaponItem.Ammo.HasValue) jo.Add("Ammo", weaponItem.Ammo.Value);
                    if (weaponItem.Firemode.HasValue) jo.Add("FireMode", weaponItem.Firemode.Value.ToString());
                    if (weaponItem.Barrel != null) jo.Add("Barrel", JObject.FromObject(weaponItem.Barrel));
                    if (weaponItem.Sight != null) jo.Add("Sight", JObject.FromObject(weaponItem.Sight));
                    if (weaponItem.Tactical != null) jo.Add("Tactical", JObject.FromObject(weaponItem.Tactical));
                    if (weaponItem.Grip != null) jo.Add("Grip", JObject.FromObject(weaponItem.Grip));
                    if (weaponItem.Magazine != null) jo.Add("Magazine", JObject.FromObject(weaponItem.Magazine));
                }
            }

            jo.WriteTo(writer);
        }
    }
}