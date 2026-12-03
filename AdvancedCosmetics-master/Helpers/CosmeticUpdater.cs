using System;
using System.Collections.Generic;
using System.Reflection;
using SDG.NetPak;
using SDG.NetTransport;
using SDG.Unturned;
using SDG.Provider;
using Steamworks;
using Feli.OpenMod.AdvancedCosmetics.Models;

namespace Feli.OpenMod.AdvancedCosmetics.Helpers
{
    public static class CosmeticUpdater
    {
        public static Dictionary<int, UnturnedEconInfo> GetEconInfo()
        {
            var prop = typeof(TempSteamworksEconomy).GetProperty("econInfo", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (prop != null) return prop.GetValue(null) as Dictionary<int, UnturnedEconInfo>;

            var field = typeof(TempSteamworksEconomy).GetField("econInfo", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) return field.GetValue(null) as Dictionary<int, UnturnedEconInfo>;

            return null;
        }

        public static void RefreshPlayerVisuals(Player player, PlayerCosmetics cosmetics, Dictionary<int, UnturnedEconInfo> econInfo)
        {
            if (player == null || cosmetics == null) return;

            var steamPlayer = player.channel.owner;

            // 1. Update SteamPlayer's internal cosmetic item IDs
            steamPlayer.hatItem = cosmetics.Hat;
            steamPlayer.maskItem = cosmetics.Mask;
            steamPlayer.glassesItem = cosmetics.Glasses;
            steamPlayer.backpackItem = cosmetics.Backpack;
            steamPlayer.shirtItem = cosmetics.Shirt;
            steamPlayer.pantsItem = cosmetics.Pants;
            steamPlayer.vestItem = cosmetics.Vest;

            // 2. Prepare GUIDs for SendClothingState
            Guid shirtGuid = GetAssetGuid(cosmetics.Shirt, econInfo) ?? player.clothing.shirtAsset?.GUID ?? Guid.Empty;
            Guid pantsGuid = GetAssetGuid(cosmetics.Pants, econInfo) ?? player.clothing.pantsAsset?.GUID ?? Guid.Empty;
            Guid hatGuid = GetAssetGuid(cosmetics.Hat, econInfo) ?? player.clothing.hatAsset?.GUID ?? Guid.Empty;
            Guid backpackGuid = GetAssetGuid(cosmetics.Backpack, econInfo) ?? player.clothing.backpackAsset?.GUID ?? Guid.Empty;
            Guid vestGuid = GetAssetGuid(cosmetics.Vest, econInfo) ?? player.clothing.vestAsset?.GUID ?? Guid.Empty;
            Guid maskGuid = GetAssetGuid(cosmetics.Mask, econInfo) ?? player.clothing.maskAsset?.GUID ?? Guid.Empty;
            Guid glassesGuid = GetAssetGuid(cosmetics.Glasses, econInfo) ?? player.clothing.glassesAsset?.GUID ?? Guid.Empty;

            // Update server-side state
            player.clothing.thirdClothes.isVisual = true;

            // 3. Invoke SendClothingState via reflection
            var sendClothingStateField = typeof(PlayerClothing).GetField("SendClothingState", BindingFlags.Static | BindingFlags.NonPublic);
            if (sendClothingStateField != null)
            {
                var sendClothingState = sendClothingStateField.GetValue(null);
                var invokeMethod = sendClothingState.GetType().GetMethod("InvokeAndLoopback", BindingFlags.Public | BindingFlags.Instance, null, new Type[] 
                { 
                    typeof(NetId), 
                    typeof(ENetReliability), 
                    typeof(List<ITransportConnection>), 
                    typeof(Action<NetPakWriter>) 
                }, null);

                if (invokeMethod != null)
                {
                    Action<NetPakWriter> writerCallback = (writer) =>
                    {
                        writer.WriteGuid(shirtGuid);
                        writer.WriteUInt8(shirtGuid != Guid.Empty ? (byte)100 : player.clothing.shirtQuality);
                        writer.WriteStateArray(player.clothing.shirtState);

                        writer.WriteGuid(pantsGuid);
                        writer.WriteUInt8(pantsGuid != Guid.Empty ? (byte)100 : player.clothing.pantsQuality);
                        writer.WriteStateArray(player.clothing.pantsState);

                        writer.WriteGuid(hatGuid);
                        writer.WriteUInt8(hatGuid != Guid.Empty ? (byte)100 : player.clothing.hatQuality);
                        writer.WriteStateArray(player.clothing.hatState);

                        writer.WriteGuid(backpackGuid);
                        writer.WriteUInt8(backpackGuid != Guid.Empty ? (byte)100 : player.clothing.backpackQuality);
                        writer.WriteStateArray(player.clothing.backpackState);

                        writer.WriteGuid(vestGuid);
                        writer.WriteUInt8(vestGuid != Guid.Empty ? (byte)100 : player.clothing.vestQuality);
                        writer.WriteStateArray(player.clothing.vestState);

                        writer.WriteGuid(maskGuid);
                        writer.WriteUInt8(maskGuid != Guid.Empty ? (byte)100 : player.clothing.maskQuality);
                        writer.WriteStateArray(player.clothing.maskState);

                        writer.WriteGuid(glassesGuid);
                        writer.WriteUInt8(glassesGuid != Guid.Empty ? (byte)100 : player.clothing.glassesQuality);
                        writer.WriteStateArray(player.clothing.glassesState);

                        writer.WriteBit(true); // isVisual
                        writer.WriteBit(player.clothing.isSkinned); // isSkinned
                        writer.WriteBit(player.clothing.isMythic);
                    };

                    var transportConnections = Provider.GatherRemoteClientConnections();
                    try
                    {
                        invokeMethod.Invoke(sendClothingState, new object[] 
                        { 
                            player.clothing.GetNetId(), 
                            ENetReliability.Reliable, 
                            transportConnections, 
                            writerCallback 
                        });
                    }
                    finally
                    {
                        // Manual cleanup if needed, but usually GatherRemoteClientConnections returns a list that doesn't need disposal in older versions
                        // In newer versions it might be PooledTransportConnectionList which needs TransportConnectionListPool.Release
                    }

                    // Update client-side player instance if they are on the server
                    if (steamPlayer != null)
                    {
                        steamPlayer.hatItem = cosmetics.Hat;
                        steamPlayer.maskItem = cosmetics.Mask;
                        steamPlayer.glassesItem = cosmetics.Glasses;
                        steamPlayer.backpackItem = cosmetics.Backpack;
                        steamPlayer.shirtItem = cosmetics.Shirt;
                        steamPlayer.pantsItem = cosmetics.Pants;
                        steamPlayer.vestItem = cosmetics.Vest;
                        steamPlayer.skinItems = cosmetics.SkinItems.ToArray();
                    }
                }
            }
        }

        private static Guid? GetAssetGuid(int itemdefid, Dictionary<int, UnturnedEconInfo> econInfo)
        {
            if (itemdefid == 0) return null;
            
            // 1. Try to find in our econInfo dictionary (most reliable for server-side)
            if (econInfo != null && econInfo.TryGetValue(itemdefid, out var info))
            {
                // Use reflection for target_game_asset_guid as it might be named differently or missing in some assembly versions
                Guid guid = Guid.Empty;
                var guidField = typeof(UnturnedEconInfo).GetField("target_game_asset_guid", BindingFlags.Public | BindingFlags.Instance);
                if (guidField != null)
                {
                    guid = (Guid)guidField.GetValue(info);
                }
                else
                {
                    var guidProperty = typeof(UnturnedEconInfo).GetProperty("target_game_asset_guid", BindingFlags.Public | BindingFlags.Instance);
                    if (guidProperty != null)
                    {
                        guid = (Guid)guidProperty.GetValue(info);
                    }
                }

                if (guid != Guid.Empty) return guid;
            }

            // 2. Fallback to economy service
            Guid economyGuid = Provider.provider.economyService.getInventoryItemGuid(itemdefid);
            if (economyGuid != Guid.Empty) return economyGuid;

            return null;
        }
    }
}
