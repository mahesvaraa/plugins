using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SDG.Provider;
using SDG.Unturned;

namespace Feli.OpenMod.AdvancedCosmetics.Models
{
    public class PlayerCosmetics
    {
        public ulong PlayerId { get; set; }
        public int Hat { get; set; }
        public int Mask { get; set; }
        public int Glasses { get; set; }
        public int Backpack { get; set; }
        public int Shirt { get; set; }
        public int Pants { get; set; }
        public int Vest { get; set; }
        public List<int> SkinItems { get; }

        public PlayerCosmetics()
        {
            SkinItems = new List<int>();
        }
        
        public PlayerCosmetics(ulong playerId)
        {
            PlayerId = playerId;
            SkinItems = new List<int>();
        }
        
        public void ApplyCosmetics(SteamPending pending)
        {
            pending.hatItem = Hat == 0 ? pending.hatItem : Hat;
            pending.maskItem = Mask == 0 ? pending.maskItem : Mask;
            pending.glassesItem = Glasses == 0 ? pending.glassesItem : Glasses;
            pending.backpackItem = Backpack == 0 ? pending.backpackItem : Backpack;
            pending.shirtItem = Shirt == 0 ? pending.shirtItem : Shirt;
            pending.pantsItem = Pants == 0 ? pending.pantsItem : Pants;
            pending.vestItem = Vest == 0 ? pending.vestItem : Vest;
            
            var skins = pending.skinItems.ToList();
            skins.AddRange(SkinItems);

            pending.skinItems = skins.ToArray();
        }

        public void AddCosmetic(UnturnedEconInfo info, Dictionary<int, UnturnedEconInfo> econInfoDict = null)
        {
            var typeValue = string.Empty;
            var typeField = typeof(UnturnedEconInfo).GetField("display_type", BindingFlags.Public | BindingFlags.Instance) 
                            ?? typeof(UnturnedEconInfo).GetField("type", BindingFlags.Public | BindingFlags.Instance);
            
            if (typeField != null)
            {
                typeValue = typeField.GetValue(info) as string;
            }
            else
            {
                var typeProp = typeof(UnturnedEconInfo).GetProperty("display_type", BindingFlags.Public | BindingFlags.Instance)
                               ?? typeof(UnturnedEconInfo).GetProperty("type", BindingFlags.Public | BindingFlags.Instance);
                if (typeProp != null)
                {
                    typeValue = typeProp.GetValue(info) as string;
                }
            }

            if (string.IsNullOrEmpty(typeValue))
                return;

            var type = typeValue.ToLower();
            if (type.Contains("backpack"))
            {
                Backpack = info.itemdefid;
            }
            else if (type.Contains("glasses"))
            {
                Glasses = info.itemdefid;
            }
            else if (type.Contains("hat"))
            {
                Hat = info.itemdefid;
            }
            else if (type.Contains("mask"))
            {
                Mask = info.itemdefid;
            }
            else if (type.Contains("pants"))
            {
                Pants = info.itemdefid;
            }
            else if (type.Contains("shirt"))
            {
                Shirt = info.itemdefid;
            }
            else if (type.Contains("vest"))
            {
                Vest = info.itemdefid;
            }
            else if(type.Contains("skin"))
            {
                if (!SkinItems.Contains(info.itemdefid))
                {
                    var targetGuid = Guid.Empty;
                    FieldInfo guidField = typeof(UnturnedEconInfo).GetField("target_game_asset_guid", BindingFlags.Public | BindingFlags.Instance);
                    PropertyInfo guidProp = typeof(UnturnedEconInfo).GetProperty("target_game_asset_guid", BindingFlags.Public | BindingFlags.Instance);
                    
                    if (guidField != null) targetGuid = (Guid)guidField.GetValue(info);
                    else if (guidProp != null) targetGuid = (Guid)guidProp.GetValue(info);

                    if (targetGuid != Guid.Empty)
                    {
                        var dict = econInfoDict ?? Helpers.CosmeticUpdater.GetEconInfo();
                        if (dict != null)
                        {
                            for (int i = SkinItems.Count - 1; i >= 0; i--)
                            {
                                if (dict.TryGetValue(SkinItems[i], out var existingInfo))
                                {
                                    Guid existingTarget = Guid.Empty;
                                    
                                    // Re-check reflection for each existing info just in case
                                    var currentGuidField = typeof(UnturnedEconInfo).GetField("target_game_asset_guid", BindingFlags.Public | BindingFlags.Instance);
                                    var currentGuidProp = typeof(UnturnedEconInfo).GetProperty("target_game_asset_guid", BindingFlags.Public | BindingFlags.Instance);
                                    
                                    if (currentGuidField != null) existingTarget = (Guid)currentGuidField.GetValue(existingInfo);
                                    else if (currentGuidProp != null) existingTarget = (Guid)currentGuidProp.GetValue(existingInfo);

                                    if (existingTarget == targetGuid)
                                    {
                                        SkinItems.RemoveAt(i);
                                    }
                                }
                            }
                        }
                    }

                    SkinItems.Add(info.itemdefid);
                }
            }
        }
    }
}