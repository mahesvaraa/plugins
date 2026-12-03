using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SkinChanger.Models;
using Steamworks;
using SDG.Unturned;
using UnityEngine;

[assembly: PluginMetadata("SkinChanger", Author = "Danila", DisplayName = "Skin Changer")]

namespace SkinChanger
{
    public class SkinChangerPlugin : OpenModUnturnedPlugin
    {
        public readonly ILogger<SkinChangerPlugin> m_Logger;
        public static SkinChangerPlugin Instance { get; private set; }
        
        // SteamID -> SkinData
        public ConcurrentDictionary<CSteamID, PlayerSkinData> PlayerSkins { get; } = new ConcurrentDictionary<CSteamID, PlayerSkinData>();

        public SkinChangerPlugin(IServiceProvider serviceProvider, ILogger<SkinChangerPlugin> logger) : base(serviceProvider)
        {
            m_Logger = logger;
            Instance = this;
        }

        protected override async UniTask OnLoadAsync()
        {
            Instance = this;
            var harmony = new HarmonyLib.Harmony("com.danila.skinchanger");
            
            // Manual patch for Provider.accept to avoid AmbiguousMatchException
            try 
            {
                var types = new Type[] { 
                    typeof(SteamPlayerID), typeof(bool), typeof(bool), typeof(byte), typeof(byte), typeof(byte), 
                    typeof(UnityEngine.Color), typeof(UnityEngine.Color), typeof(UnityEngine.Color), typeof(UnityEngine.Color), typeof(bool), 
                    typeof(int), typeof(int), typeof(int), typeof(int), typeof(int), typeof(int), typeof(int), 
                    typeof(int[]), typeof(string[]), typeof(string[]), typeof(EPlayerSkillset), typeof(string), typeof(CSteamID), typeof(EClientPlatform)
                };

                var method = HarmonyLib.AccessTools.Method(typeof(Provider), "accept", types);
                if (method != null)
                {
                    var prefixMethod = typeof(Patches.ProviderPatch).GetMethod("Prefix", new Type[] { 
                        typeof(SteamPlayerID), typeof(bool), typeof(bool), typeof(byte), typeof(byte), typeof(byte), 
                        typeof(UnityEngine.Color), typeof(UnityEngine.Color), typeof(UnityEngine.Color), typeof(UnityEngine.Color), typeof(bool), 
                        typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), 
                        typeof(int[]).MakeByRefType(), typeof(string[]).MakeByRefType(), typeof(string[]).MakeByRefType(), typeof(EPlayerSkillset), typeof(string), typeof(CSteamID), typeof(EClientPlatform)
                    });

                    if (prefixMethod != null)
                    {
                        harmony.Patch(method, prefix: new HarmonyLib.HarmonyMethod(prefixMethod));
                        m_Logger.LogInformation("Successfully patched Provider.accept manually.");
                    }
                    else 
                    {
                        m_Logger.LogError("Could not find ProviderPatch.Prefix method for manual patching!");
                    }
                }
                else 
                {
                    m_Logger.LogError("Could not find Provider.accept method for manual patching!");
                }
            }
            catch (Exception ex)
            {
                m_Logger.LogError($"Error during manual patching of Provider.accept: {ex}");
            }

            // Patch everything else (SteamPlayerPatch)
            harmony.PatchAll(typeof(SkinChangerPlugin).Assembly);

            m_Logger.LogInformation("SkinChanger plugin loaded!");
            await UniTask.CompletedTask;
        }

        protected override async UniTask OnUnloadAsync()
        {
            m_Logger.LogInformation("SkinChanger plugin unloaded!");
            await UniTask.CompletedTask;
        }

        public void SetPlayerSkin(CSteamID steamId, ushort itemId, int skinDefId)
        {
            var data = PlayerSkins.GetOrAdd(steamId, _ => new PlayerSkinData());

            // skinDefId -1 means "reset to original"
            if (skinDefId == -1)
            {
                data.Skins.Remove(itemId);
            }
            else
            {
                data.Skins[itemId] = skinDefId;
            }

            // Update SteamPlayer fields for clothing if needed
            var player = PlayerTool.getPlayer(steamId);
            if (player != null && player.channel != null && player.channel.owner != null)
            {
                var steamPlayer = player.channel.owner;
                var itemAsset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
                if (itemAsset != null)
                {
                    // If resetting, we should ideally set it back to what's in steamPlayer.itemSkins
                    // but for now 0 is a safe default for "no skin" or "original" if overridden.
                    int finalSkinId = skinDefId == -1 ? 0 : skinDefId;

                    switch (itemAsset.type)
                    {
                        case EItemType.SHIRT: steamPlayer.shirtItem = finalSkinId; break;
                        case EItemType.PANTS: steamPlayer.pantsItem = finalSkinId; break;
                        case EItemType.HAT: steamPlayer.hatItem = finalSkinId; break;
                        case EItemType.BACKPACK: steamPlayer.backpackItem = finalSkinId; break;
                        case EItemType.VEST: steamPlayer.vestItem = finalSkinId; break;
                        case EItemType.MASK: steamPlayer.maskItem = finalSkinId; break;
                        case EItemType.GLASSES: steamPlayer.glassesItem = finalSkinId; break;
                    }

                    // Also update itemSkins dictionary for weapons and general items
                    if (steamPlayer.itemSkins != null)
                    {
                        if (skinDefId == -1)
                        {
                            steamPlayer.itemSkins.Remove(itemId);
                        }
                        else
                        {
                            steamPlayer.itemSkins[itemId] = skinDefId;
                        }
                    }
                }
            }
        }

        public bool TryGetPlayerSkin(CSteamID steamId, ushort itemId, out int skinId)
        {
            skinId = 0;
            return PlayerSkins.TryGetValue(steamId, out var data) && data.Skins.TryGetValue(itemId, out skinId);
        }
    }
}
