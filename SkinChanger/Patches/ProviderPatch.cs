using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using SkinChanger.Models;

namespace SkinChanger.Patches
{
    // Patched manually in SkinChangerPlugin to avoid AmbiguousMatchException
    public static class ProviderPatch
    {
        [HarmonyPrefix]
        public static void Prefix(
            SteamPlayerID playerID, 
            bool isPro, 
            bool isAdmin, 
            byte face, 
            byte hair, 
            byte beard, 
            Color skin, 
            Color color, 
            Color markerColor, 
            Color beardColor,
            bool hand, 
            ref int shirtItem, 
            ref int pantsItem, 
            ref int hatItem, 
            ref int backpackItem, 
            ref int vestItem, 
            ref int maskItem, 
            ref int glassesItem, 
            ref int[] skinItems, 
            ref string[] skinTags, 
            ref string[] skinDynamicProps, 
            EPlayerSkillset skillset, 
            string language, 
            CSteamID lobbyID,
            EClientPlatform clientPlatform)
        {
            if (SkinChangerPlugin.Instance == null)
                return;

            if (SkinChangerPlugin.Instance.PlayerSkins.TryGetValue(playerID.steamID, out var data))
            {
                if (skinItems == null) skinItems = new int[0];
                if (skinTags == null) skinTags = new string[0];
                if (skinDynamicProps == null) skinDynamicProps = new string[0];

                List<int> newItems = skinItems.ToList();
                List<string> newTags = skinTags.ToList();
                List<string> newProps = skinDynamicProps.ToList();

                foreach (var pair in data.Skins)
                {
                    ushort itemId = pair.Key;
                    int skinDefId = pair.Value;

                    if (skinDefId <= 0) continue;

                    var asset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
                    if (asset != null)
                    {
                        switch (asset.type)
                        {
                            case EItemType.SHIRT: shirtItem = skinDefId; break;
                            case EItemType.PANTS: pantsItem = skinDefId; break;
                            case EItemType.HAT: hatItem = skinDefId; break;
                            case EItemType.BACKPACK: backpackItem = skinDefId; break;
                            case EItemType.VEST: vestItem = skinDefId; break;
                            case EItemType.MASK: maskItem = skinDefId; break;
                            case EItemType.GLASSES: glassesItem = skinDefId; break;
                        }
                    }

                    if (!newItems.Contains(skinDefId))
                    {
                        newItems.Add(skinDefId);
                        newTags.Add("");
                        newProps.Add("");
                    }
                }

                skinItems = newItems.ToArray();
                skinTags = newTags.ToArray();
                skinDynamicProps = newProps.ToArray();
            }
        }
    }
}
