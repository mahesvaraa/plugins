using UEssentialsOpenMod.Extensions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UEssentialsOpenMod.Modules.Kit.Models;
using UEssentialsOpenMod.Services;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Player.Commands
{
    [Command("save")]
    [CommandDescription("Saves your current inventory to a slot.")]
    [CommandSyntax("<slot>")]
    [RegisterCommandPermission("uessentials.save")]
    public class CommandSaveInventory : UnturnedCommand
    {
        private readonly IInventorySaveService m_InventorySaveService;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandSaveInventory(
            IInventorySaveService inventorySaveService,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_InventorySaveService = inventorySaveService;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count != 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (Context.Actor is not UnturnedUser player)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            string slot = Context.Parameters[0];
            var items = ScanInventory(player.Player.Player);

            await m_InventorySaveService.SaveInventoryAsync(player.Id, slot, items);
            await Context.Actor.PrintHintAsync(m_StringLocalizer["INVENTORY_SAVED", slot]);
        }

        private List<AbstractKitItem> ScanInventory(SDG.Unturned.Player unturnedPlayer)
        {
            var items = new List<AbstractKitItem>();

            // Clothing
            if (unturnedPlayer.clothing.backpack != 0) items.Add(new KitClothing(unturnedPlayer.clothing.backpack, unturnedPlayer.clothing.backpackQuality, KitClothingType.Backpack));
            if (unturnedPlayer.clothing.glasses != 0) items.Add(new KitClothing(unturnedPlayer.clothing.glasses, unturnedPlayer.clothing.glassesQuality, KitClothingType.Glasses));
            if (unturnedPlayer.clothing.hat != 0) items.Add(new KitClothing(unturnedPlayer.clothing.hat, unturnedPlayer.clothing.hatQuality, KitClothingType.Hat));
            if (unturnedPlayer.clothing.mask != 0) items.Add(new KitClothing(unturnedPlayer.clothing.mask, unturnedPlayer.clothing.maskQuality, KitClothingType.Mask));
            if (unturnedPlayer.clothing.pants != 0) items.Add(new KitClothing(unturnedPlayer.clothing.pants, unturnedPlayer.clothing.pantsQuality, KitClothingType.Pants));
            if (unturnedPlayer.clothing.shirt != 0) items.Add(new KitClothing(unturnedPlayer.clothing.shirt, unturnedPlayer.clothing.shirtQuality, KitClothingType.Shirt));
            if (unturnedPlayer.clothing.vest != 0) items.Add(new KitClothing(unturnedPlayer.clothing.vest, unturnedPlayer.clothing.vestQuality, KitClothingType.Vest));

            // Inventory pages
            for (byte page = 0; page < PlayerInventory.PAGES; page++)
            {
                if (page == PlayerInventory.AREA) continue;

                var itemCount = unturnedPlayer.inventory.getItemCount(page);
                for (byte i = 0; i < itemCount; i++)
                {
                    var itemJar = unturnedPlayer.inventory.getItem(page, i);
                    if (itemJar != null && itemJar.item != null)
                    {
                        var asset = Assets.find(EAssetType.ITEM, itemJar.item.id);
                        if (asset is ItemGunAsset)
                        {
                            byte[] state = itemJar.item.state;
                            var weapon = new KitItemWeapon(itemJar.item.id, itemJar.item.durability, 1, null, null);

                            if (state != null && state.Length >= 12)
                            {
                                ushort sight = BitConverter.ToUInt16(state, 0);
                                ushort tactical = BitConverter.ToUInt16(state, 2);
                                ushort grip = BitConverter.ToUInt16(state, 4);
                                ushort barrel = BitConverter.ToUInt16(state, 6);
                                ushort magazine = BitConverter.ToUInt16(state, 8);
                                byte ammo = state[10];
                                EFiremode firemode = (EFiremode)state[11];

                                weapon.Ammo = ammo;
                                weapon.Firemode = firemode;
                                if (sight != 0) weapon.Sight = new Attachment(sight, 100);
                                if (tactical != 0) weapon.Tactical = new Attachment(tactical, 100);
                                if (grip != 0) weapon.Grip = new Attachment(grip, 100);
                                if (barrel != 0) weapon.Barrel = new Attachment(barrel, 100);
                                if (magazine != 0) weapon.Magazine = new Attachment(magazine, 100);
                            }

                            items.Add(weapon);
                        }
                        else if (asset is ItemMagazineAsset || asset is ItemSupplyAsset)
                        {
                            byte ammo = itemJar.item.state.Length > 0 ? itemJar.item.state[0] : (byte)0;
                            items.Add(new KitItemMagazine(itemJar.item.id, itemJar.item.durability, 1, ammo));
                        }
                        else
                        {
                            items.Add(new KitItem(itemJar.item.id, itemJar.item.durability, 1));
                        }
                    }
                }
            }

            return items;
        }
    }
}
