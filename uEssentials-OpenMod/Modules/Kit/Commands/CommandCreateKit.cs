#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Eventing;
using OpenMod.API.Plugins;
using OpenMod.API.Ioc;
using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using UEssentialsOpenMod.Modules.Kit.Services;
using UEssentialsOpenMod.Modules.Kit.Models;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;
using SDG.Unturned;
using OpenMod.Unturned.Players.Clothing;
using KitModel = UEssentialsOpenMod.Modules.Kit.Models.Kit;

namespace UEssentialsOpenMod.Modules.Kit.Commands
{
    [Command("createkit")]
    [CommandDescription("Creates a new kit.")]
    [RegisterCommandPermission("uessentials.createkit")]
    public class CommandCreateKit : UnturnedCommand
    {
        private readonly IKitManager m_KitManager;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandCreateKit(
            IKitManager kitManager,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_KitManager = kitManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await CheckPermissionAsync("uessentials.createkit");

            if (Context.Parameters.Count < 1 || Context.Parameters.Count > 4)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (Context.Actor is not UnturnedUser player)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            var kitName = Context.Parameters[0];

            if (m_KitManager.Contains(kitName))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["KIT_ALREADY_EXIST", kitName]);
                return;
            }

            uint cooldown = 0;
            if (Context.Parameters.Count >= 2 && !uint.TryParse(Context.Parameters[1], out cooldown))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[1]]);
                return;
            }

            decimal cost = 0;
            if (Context.Parameters.Count >= 3 && !decimal.TryParse(Context.Parameters[2], out cost))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", Context.Parameters[2]]);
                return;
            }

            bool resetCooldownWhenDie = false;
            if (Context.Parameters.Count >= 4 && !bool.TryParse(Context.Parameters[3], out resetCooldownWhenDie))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_BOOLEAN", Context.Parameters[3]]);
                return;
            }

            var newKit = new KitModel { Name = kitName, Cooldown = cooldown, Cost = cost, ResetCooldownWhenDie = resetCooldownWhenDie };
            
            // Scan items from inventory
            var items = new List<AbstractKitItem>();
            var unturnedPlayer = player.Player.Player;
            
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
                        if (asset is ItemGunAsset gunAsset)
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

            newKit.Items = items;
            m_KitManager.Add(newKit);
            await m_KitManager.SaveAsync();

            await Context.Actor.PrintHintAsync(m_StringLocalizer["CREATED_KIT", kitName]);
        }
    }
}



