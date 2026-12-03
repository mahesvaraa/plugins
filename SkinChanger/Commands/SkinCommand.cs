using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Provider;
using SDG.Unturned;
using SDG.NetPak;
using SDG.NetTransport;
using SkinChanger.Models;
using UnityEngine;

namespace SkinChanger.Commands
{
    [Command("skin")]
    [CommandAlias("skins")]
    [CommandDescription("Изменить скин на предмет")]
    [CommandSyntax("<предмет> <скин>")]
    [CommandActor(typeof(UnturnedUser))]
    public class SkinCommand : UnturnedCommand
    {
        public SkinCommand(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();
            if (Context.Parameters.Count < 2)
            {
                throw new CommandWrongUsageException(Context);
            }

            var unturnedUser = (UnturnedUser)Context.Actor;
            var player = unturnedUser.Player.Player;
            string itemSearch = await Context.Parameters.GetAsync<string>(0);
            string skinSearch = await Context.Parameters.GetAsync<string>(1);

            // Find Item
            ItemAsset itemAsset = null;
            if (ushort.TryParse(itemSearch, out ushort itemId))
            {
                itemAsset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
            }
            else
            {
                var assets = new List<ItemAsset>();
                Assets.find<ItemAsset>(assets);
                itemAsset = assets.FirstOrDefault(x => x != null && x.itemName != null && x.itemName.Contains(itemSearch, StringComparison.OrdinalIgnoreCase));
            }

            if (itemAsset == null)
            {
                await Context.Actor.PrintMessageAsync($"Предмет '{itemSearch}' не найден.");
                return;
            }

            if (skinSearch.Equals("none", StringComparison.OrdinalIgnoreCase) || skinSearch.Equals("0", StringComparison.OrdinalIgnoreCase))
            {
                SkinChangerPlugin.Instance.SetPlayerSkin(player.channel.owner.playerID.steamID, itemAsset.id, 0);
                await Context.Actor.PrintMessageAsync($"Скин на {itemAsset.itemName} убран.");
                await UniTask.SwitchToMainThread();
                RefreshPlayerVisuals(player);
                return;
            }

            if (skinSearch.Equals("reset", StringComparison.OrdinalIgnoreCase))
            {
                SkinChangerPlugin.Instance.SetPlayerSkin(player.channel.owner.playerID.steamID, itemAsset.id, -1);
                await Context.Actor.PrintMessageAsync($"Скин на {itemAsset.itemName} сброшен к стандартному.");
                await UniTask.SwitchToMainThread();
                RefreshPlayerVisuals(player);
                return;
            }

            // Find Skin
            object skinInfo = null;
            
            var econInfoProperty = typeof(TempSteamworksEconomy).GetProperty("econInfo", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (econInfoProperty == null)
            {
                await Context.Actor.PrintMessageAsync("Ошибка: не удалось получить доступ к базе скинов.");
                return;
            }

            var econInfo = econInfoProperty.GetValue(null);
            if (econInfo == null)
            {
                await Context.Actor.PrintMessageAsync("Ошибка: база скинов пуста.");
                return;
            }

            var valuesProperty = econInfo.GetType().GetProperty("Values");
            var values = valuesProperty?.GetValue(econInfo) as System.Collections.IEnumerable;
            
            if (values == null)
            {
                await Context.Actor.PrintMessageAsync("Ошибка: не удалось получить значения базы скинов.");
                return;
            }

            // Cache reflection
            var econInfoType = typeof(UnturnedEconInfo);
            var itemDefIdField = econInfoType.GetField("itemdefid");
            var itemSkinField = econInfoType.GetField("item_skin");
            var itemEffectField = econInfoType.GetField("item_effect");
            var nameField = econInfoType.GetField("name");
            var targetGuidField = econInfoType.GetField("target_game_asset_guid");
            
            if (int.TryParse(skinSearch, out int skinId))
            {
                foreach (var obj in values)
                {
                    if (obj != null && (int)(itemDefIdField?.GetValue(obj) ?? 0) == skinId)
                    {
                        skinInfo = obj;
                        break;
                    }
                }
            }
            else
            {
                var itemGuid = itemAsset.GUID;
                var itemName = itemAsset.itemName;

                foreach (var obj in values)
                {
                    if (obj == null) continue;

                    try 
                    {
                        int item_skin = (int)(itemSkinField?.GetValue(obj) ?? 0);
                        int item_effect = (int)(itemEffectField?.GetValue(obj) ?? 0);
                        if (item_skin == 0 && item_effect == 0) continue;

                        string skinName = (string)nameField?.GetValue(obj);
                        if (!string.IsNullOrEmpty(skinName) && skinName.Contains(skinSearch, StringComparison.OrdinalIgnoreCase))
                        {
                            if (targetGuidField != null)
                            {
                                var targetGuid = (Guid)targetGuidField.GetValue(obj);
                                if (targetGuid != Guid.Empty && targetGuid == itemGuid)
                                {
                                    skinInfo = obj;
                                    break;
                                }
                            }

                            if (!string.IsNullOrEmpty(itemName) && skinName.Contains(itemName, StringComparison.OrdinalIgnoreCase))
                            {
                                skinInfo = obj;
                                break;
                            }
                        }
                    }
                    catch { continue; }
                }
            }

            if (skinInfo == null)
            {
                await Context.Actor.PrintMessageAsync($"Скин '{skinSearch}' для {itemAsset.itemName} не найден.");
                return;
            }

            int finalSkinDefId = (int)(itemDefIdField?.GetValue(skinInfo) ?? 0);
            string finalSkinName = (string)nameField?.GetValue(skinInfo);
            Guid targetAssetGuid = (Guid)(targetGuidField?.GetValue(skinInfo) ?? Guid.Empty);

            await Context.Actor.PrintMessageAsync($"Найдено: {finalSkinName} (ID: {finalSkinDefId}, GUID: {targetAssetGuid})");

            SkinChangerPlugin.Instance.SetPlayerSkin(player.channel.owner.playerID.steamID, itemAsset.id, finalSkinDefId);
            
            // If it's a clothing item and we have a target asset GUID, swap it for visuals
            if (targetAssetGuid != Guid.Empty)
            {
                await UniTask.SwitchToMainThread();
                var skinAsset = Assets.find(targetAssetGuid);
                if (skinAsset != null)
                {
                    await Context.Actor.PrintMessageAsync($"Применяем ассет: {skinAsset.name} ({skinAsset.GetType().Name})");
                    if (itemAsset.type == EItemType.SHIRT && skinAsset is ItemShirtAsset shirt) player.clothing.askWearShirt(shirt, player.clothing.shirtQuality, player.clothing.shirtState, true);
                    else if (itemAsset.type == EItemType.PANTS && skinAsset is ItemPantsAsset pants) player.clothing.askWearPants(pants, player.clothing.pantsQuality, player.clothing.pantsState, true);
                    else if (itemAsset.type == EItemType.HAT && skinAsset is ItemHatAsset hat) player.clothing.askWearHat(hat, player.clothing.hatQuality, player.clothing.hatState, true);
                    else if (itemAsset.type == EItemType.BACKPACK && skinAsset is ItemBackpackAsset backpack) player.clothing.askWearBackpack(backpack, player.clothing.backpackQuality, player.clothing.backpackState, true);
                    else if (itemAsset.type == EItemType.VEST && skinAsset is ItemVestAsset vest) player.clothing.askWearVest(vest, player.clothing.vestQuality, player.clothing.vestState, true);
                    else if (itemAsset.type == EItemType.MASK && skinAsset is ItemMaskAsset mask) player.clothing.askWearMask(mask, player.clothing.maskQuality, player.clothing.maskState, true);
                    else if (itemAsset.type == EItemType.GLASSES && skinAsset is ItemGlassesAsset glasses) player.clothing.askWearGlasses(glasses, player.clothing.glassesQuality, player.clothing.glassesState, true);
                    else if (itemAsset.type == EItemType.GUN || itemAsset.type == EItemType.MELEE)
                    {
                        // Weapons don't need to be swapped, they use itemSkins dictionary which is updated in SetPlayerSkin
                        await Context.Actor.PrintMessageAsync("Скин для оружия применен.");
                    }
                    else
                    {
                        await Context.Actor.PrintMessageAsync($"Предупреждение: Ассет типа {skinAsset.GetType().Name} не подходит для {itemAsset.type}");
                    }
                }
                else
                {
                    await Context.Actor.PrintMessageAsync($"Ошибка: Ассет с GUID {targetAssetGuid} не найден в игре.");
                }
            }
            else
            {
                await Context.Actor.PrintMessageAsync("Для этого типа скина (текстурного) может потребоваться перезаход на сервер.");
            }

            await Context.Actor.PrintMessageAsync($"Скин на {itemAsset.itemName} изменен на {finalSkinName}!");

            // Sync visuals
            await UniTask.SwitchToMainThread();
            RefreshPlayerVisuals(player);
        }

        private void RefreshPlayerVisuals(Player player)
        {
            try
            {
                // 1. Prepare clothing GUIDs
                Guid shirtGuid = player.clothing.shirtAsset?.GUID ?? Guid.Empty;
                Guid pantsGuid = player.clothing.pantsAsset?.GUID ?? Guid.Empty;
                Guid hatGuid = player.clothing.hatAsset?.GUID ?? Guid.Empty;
                Guid backpackGuid = player.clothing.backpackAsset?.GUID ?? Guid.Empty;
                Guid vestGuid = player.clothing.vestAsset?.GUID ?? Guid.Empty;
                Guid maskGuid = player.clothing.maskAsset?.GUID ?? Guid.Empty;
                Guid glassesGuid = player.clothing.glassesAsset?.GUID ?? Guid.Empty;

                if (SkinChangerPlugin.Instance.PlayerSkins.TryGetValue(player.channel.owner.playerID.steamID, out var skinData))
                {
                    foreach (var pair in skinData.Skins)
                    {
                        ushort itemId = pair.Key;
                        int skinId = pair.Value;
                        if (skinId == 0) continue;

                        try
                        {
                            var asset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
                            if (asset == null) continue;

                            Guid skinAssetGuid = Provider.provider.economyService.getInventoryItemGuid(skinId);
                            if (skinAssetGuid == Guid.Empty)
                            {
                                // Texture skin - use original asset GUID and hope client has it in itemSkins
                                skinAssetGuid = asset.GUID;
                            }

                            switch (asset.type)
                            {
                                case EItemType.SHIRT: 
                                    shirtGuid = skinAssetGuid; 
                                    player.channel.owner.shirtItem = skinId;
                                    break;
                                case EItemType.PANTS: 
                                    pantsGuid = skinAssetGuid; 
                                    player.channel.owner.pantsItem = skinId;
                                    break;
                                case EItemType.HAT: 
                                    hatGuid = skinAssetGuid; 
                                    player.channel.owner.hatItem = skinId;
                                    break;
                                case EItemType.BACKPACK: 
                                    backpackGuid = skinAssetGuid; 
                                    player.channel.owner.backpackItem = skinId;
                                    break;
                                case EItemType.VEST: 
                                    vestGuid = skinAssetGuid; 
                                    player.channel.owner.vestItem = skinId;
                                    break;
                                case EItemType.MASK: 
                                    maskGuid = skinAssetGuid; 
                                    player.channel.owner.maskItem = skinId;
                                    break;
                                case EItemType.GLASSES: 
                                    glassesGuid = skinAssetGuid; 
                                    player.channel.owner.glassesItem = skinId;
                                    break;
                            }
                        }
                        catch { }
                    }
                }

                // 2. Invoke SendClothingState via reflection
                var sendClothingStateField = typeof(PlayerClothing).GetField("SendClothingState", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                if (sendClothingStateField != null)
                {
                    var sendClothingState = sendClothingStateField.GetValue(null);
                    var invokeMethod = sendClothingState.GetType().GetMethod("InvokeAndLoopback", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance, null, new Type[] { typeof(NetId), typeof(ENetReliability), typeof(List<ITransportConnection>), typeof(Action<NetPakWriter>) }, null);
                    if (invokeMethod != null)
                    {
                        // Action<NetPakWriter> callback
                        Action<NetPakWriter> writerCallback = (writer) =>
                        {
                            writer.WriteGuid(shirtGuid);
                            writer.WriteUInt8(player.clothing.shirtQuality);
                            writer.WriteStateArray(player.clothing.shirtState);
                            writer.WriteGuid(pantsGuid);
                            writer.WriteUInt8(player.clothing.pantsQuality);
                            writer.WriteStateArray(player.clothing.pantsState);
                            writer.WriteGuid(hatGuid);
                            writer.WriteUInt8(player.clothing.hatQuality);
                            writer.WriteStateArray(player.clothing.hatState);
                            writer.WriteGuid(backpackGuid);
                            writer.WriteUInt8(player.clothing.backpackQuality);
                            writer.WriteStateArray(player.clothing.backpackState);
                            writer.WriteGuid(vestGuid);
                            writer.WriteUInt8(player.clothing.vestQuality);
                            writer.WriteStateArray(player.clothing.vestState);
                            writer.WriteGuid(maskGuid);
                            writer.WriteUInt8(player.clothing.maskQuality);
                            writer.WriteStateArray(player.clothing.maskState);
                            writer.WriteGuid(glassesGuid);
                            writer.WriteUInt8(player.clothing.glassesQuality);
                            writer.WriteStateArray(player.clothing.glassesState);
                            writer.WriteBit(true); // isVisual - true to show cosmetics/skins
                            writer.WriteBit(true); // isSkinned - true to show skins
                            writer.WriteBit(player.clothing.isMythic);
                        };

                        invokeMethod.Invoke(sendClothingState, new object[] 
                        { 
                            player.clothing.GetNetId(), 
                            ENetReliability.Reliable, 
                            Provider.GatherRemoteClientConnections(), 
                            writerCallback 
                        });
                    }
                }

                // 3. Force apply on the server-side HumanClothes to ensure consistency
                if (player.clothing.thirdClothes != null)
                {
                    player.clothing.thirdClothes.shirtGuid = shirtGuid;
                    player.clothing.thirdClothes.pantsGuid = pantsGuid;
                    player.clothing.thirdClothes.hatGuid = hatGuid;
                    player.clothing.thirdClothes.backpackGuid = backpackGuid;
                    player.clothing.thirdClothes.vestGuid = vestGuid;
                    player.clothing.thirdClothes.maskGuid = maskGuid;
                    player.clothing.thirdClothes.glassesGuid = glassesGuid;
                    player.clothing.thirdClothes.isVisual = true;
                    player.clothing.thirdClothes.apply();
                }

                if (player.clothing.characterClothes != null)
                {
                    player.clothing.characterClothes.shirtGuid = shirtGuid;
                    player.clothing.characterClothes.pantsGuid = pantsGuid;
                    player.clothing.characterClothes.hatGuid = hatGuid;
                    player.clothing.characterClothes.backpackGuid = backpackGuid;
                    player.clothing.characterClothes.vestGuid = vestGuid;
                    player.clothing.characterClothes.maskGuid = maskGuid;
                    player.clothing.characterClothes.glassesGuid = glassesGuid;
                    player.clothing.characterClothes.isVisual = true;
                    player.clothing.characterClothes.apply();
                }

                // 4. Refresh Held Item (Weapons)
                // Note: Weapon skins might still require a reconnect because they depend on SteamPlayer.itemSkins on the client.
                // But we try to refresh locally on the server.
                if (player.equipment.asset is ItemGunAsset gunAsset)
                {
                    player.equipment.applySkinVisual();
                }
            }
            catch (Exception ex)
            {
                SkinChangerPlugin.Instance.m_Logger.LogError($"Error refreshing visuals: {ex}");
            }
        }
    }
}
