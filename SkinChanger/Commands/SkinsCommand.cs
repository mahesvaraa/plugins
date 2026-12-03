using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Provider;
using SDG.Unturned;

namespace SkinChanger.Commands
{
    [Command("skins")]
    [CommandDescription("Показать доступные скины для предмета")]
    [CommandSyntax("[предмет]")]
    [CommandActor(typeof(UnturnedUser))]
    public class SkinsCommand : UnturnedCommand
    {
        public SkinsCommand(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();
            var unturnedUser = (UnturnedUser)Context.Actor;
            var player = unturnedUser.Player.Player;
            ItemAsset itemAsset = null;

            if (Context.Parameters.Count > 0)
            {
                string itemSearch = await Context.Parameters.GetAsync<string>(0);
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
            }
            else if (player.equipment.HasValidUseable)
            {
                itemAsset = player.equipment.asset;
            }

            if (itemAsset == null)
            {
                await Context.Actor.PrintMessageAsync("Предмет не найден. Возьмите предмет в руки или укажите название.");
                return;
            }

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

            var itemGuid = itemAsset.GUID;
            var itemName = itemAsset.itemName;
            var foundSkins = new List<object>();

            // Cache reflection for performance
            var econInfoType = typeof(UnturnedEconInfo);
            var itemSkinField = econInfoType.GetField("item_skin");
            var itemEffectField = econInfoType.GetField("item_effect");
            var nameField = econInfoType.GetField("name");
            var itemDefIdField = econInfoType.GetField("itemdefid");
            var targetGuidField = econInfoType.GetField("target_game_asset_guid");

            foreach (var obj in values)
            {
                if (obj == null) continue;
                
                try 
                {
                    int item_skin = (int)(itemSkinField?.GetValue(obj) ?? 0);
                    int item_effect = (int)(itemEffectField?.GetValue(obj) ?? 0);
                    
                    if (item_skin == 0 && item_effect == 0) continue;

                    if (targetGuidField != null)
                    {
                        var targetGuid = (Guid)targetGuidField.GetValue(obj);
                        if (targetGuid != Guid.Empty && targetGuid == itemGuid)
                        {
                            foundSkins.Add(obj);
                            continue;
                        }
                    }

                    string skinName = (string)nameField?.GetValue(obj);
                    if (!string.IsNullOrEmpty(skinName) && !string.IsNullOrEmpty(itemName) && skinName.Contains(itemName, StringComparison.OrdinalIgnoreCase))
                    {
                        foundSkins.Add(obj);
                    }
                }
                catch 
                {
                    continue;
                }
            }

            if (foundSkins.Count == 0)
            {
                await Context.Actor.PrintMessageAsync($"Скины для {itemAsset.itemName} не найдены.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Доступные скины для {itemAsset.itemName}:");
            
            int count = 0;
            foreach (var skin in foundSkins)
            {
                if (count >= 20) break;
                string sName = (string)nameField?.GetValue(skin);
                int sId = (int)(itemDefIdField?.GetValue(skin) ?? 0);
                sb.AppendLine($"- {sName} (ID: {sId})");
                count++;
            }

            if (foundSkins.Count > 20)
            {
                sb.AppendLine($"... и еще {foundSkins.Count - 20} скинов.");
            }

            await Context.Actor.PrintMessageAsync(sb.ToString());
        }
    }
}
