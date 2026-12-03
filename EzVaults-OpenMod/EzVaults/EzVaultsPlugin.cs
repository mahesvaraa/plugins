using EzVaults.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using OpenMod.Unturned;
using OpenMod.Common.Helpers;
using OpenMod.Unturned.Events;
using OpenMod.Unturned.Players;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Cysharp.Threading.Tasks;

[assembly: PluginMetadata("EzVaults", Author = "OpenMod Conversion", DisplayName = "EzVaults")]

namespace EzVaults
{
    public class EzVaultsPlugin : OpenModUnturnedPlugin
    {
        public static Dictionary<Player, bool> vaultBkp = new Dictionary<Player, bool>();
        public static Dictionary<Player, int> vaultCurrent = new Dictionary<Player, int>();
        public static Dictionary<Player, Items> VaultItems = new Dictionary<Player, Items>();
        public static Dictionary<Player, Items> VaultItemCache = new Dictionary<Player, Items>();
        public static Dictionary<Player, TimerEventHook> PlayTimers = new Dictionary<Player, TimerEventHook>();
        public static Dictionary<Player, Items> VaultCache = new Dictionary<Player, Items>();
        
        public static EzVaultsPlugin Instance { get; private set; }
        public EzVaultsConfig Config { get; private set; }
        public string Directory;
        
        public EzVaultsPlugin(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        public string Translate(string key, params object[] args)
        {
            var translation = GetLocalizedString(key);
            if (args.Length > 0)
            {
                return string.Format(translation, args);
            }
            return translation;
        }

        private string GetLocalizedString(string key)
        {
            var translations = new Dictionary<string, string>
            {
                { "NO_PERMISSION", "You don't have permission to any vault!" },
                { "VAULT_NO_PERMISSION", "You don't have permission to {0} vault!" },
                { "VAULT_NOT_FOUND", "Vault not found!" },
                { "VAULTS", "Vaults ({0}): {1}" },
                { "IN_VEHICLE", "Accessing Vault while in a vehicle is not allowed!" },
                { "DUPE", "Uh oh! Seems like your vault was not saved properly. Try punching with your hand, otherwise contact an Administrator!" }
            };

            return translations.TryGetValue(key, out string value) ? value : key;
        }

        protected override UniTask OnLoadAsync()
        {
            Instance = this;
            Directory = this.WorkingDirectory;
            
            Config = new EzVaultsConfig();
            Config.LoadDefaults();
            
            if (!System.IO.Directory.Exists(Path.Combine(Directory, "vaults")))
                System.IO.Directory.CreateDirectory(Path.Combine(Directory, "vaults"));
                
            for (int i = 0; i < Config.Vaulter.Count; i++)
            {
                if (!System.IO.Directory.Exists(Path.Combine(Directory, "vaults", Config.Vaulter[i].Name)))
                    System.IO.Directory.CreateDirectory(Path.Combine(Directory, "vaults", Config.Vaulter[i].Name));
            }
            
            // Subscribe to basic events
            SubscribeToEvents();
            
            Logger.LogInformation($"Loaded EzVaults: {Directory}");
            return UniTask.CompletedTask;
        }

        private void SubscribeToEvents()
        {
            try
            {
                // Basic event subscriptions
                Provider.onServerDisconnected += OnPlayerDisconnected;
                Logger.LogDebug("Events subscribed successfully");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to subscribe to events");
            }
        }

        private void OnPlayerDisconnected(Steamworks.CSteamID steamID)
        {
            var steamPlayer = Provider.clients.Find(c => c.playerID.steamID == steamID);
            if (steamPlayer != null)
            {
                SavePlayer(steamPlayer.player, true);
            }
        }

        protected override UniTask OnUnloadAsync()
        {
            Logger.LogInformation("Unloading EzVaults...");
            
            // Save all open vaults
            foreach (var player in vaultCurrent.Keys)
            {
                SavePlayer(player, true);
            }
            
            // Unsubscribe from events
            try
            {
                Provider.onServerDisconnected -= OnPlayerDisconnected;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Failed to unsubscribe from events");
            }
            
            return UniTask.CompletedTask;
        }

        public static void LoadVault(Player player, int x)
        {
            if (x != -1)
            {
                string SVault = Instance.Config.Vaulter[x].Name;
                Instance.Logger.LogInformation($"Opening vault: {SVault} for {player.channel.owner.playerID.characterName}");
                
                Items vaultItems = new Items((byte)(player.movement.getVehicle() != null ? Instance.Config.AllowVehicle : 7));
                vaultItems.resize(Instance.Config.Vaulter[x].Width, Instance.Config.Vaulter[x].Height);
                
                if (File.Exists(Path.Combine(Instance.Directory, "vaults", SVault, player.channel.owner.playerID.steamID.ToString())))
                {
                    try
                    {
                        string content = File.ReadAllText(Path.Combine(Instance.Directory, "vaults", SVault, player.channel.owner.playerID.steamID.ToString()));
                        string[] cont = content.Split(',');
                        for (int i = 0; i < cont.Length; i++)
                        {
                            try
                            {
                                string[] info = cont[i].Split('.');
                                if (ushort.TryParse(info[0], out ushort s))
                                {
                                    Item ite = new Item(s, false);
                                    if (info.Length > 4)
                                    {
                                        ite.amount = byte.Parse(info[4]);
                                        ite.durability = byte.Parse(info[5]);
                                        ite.quality = byte.Parse(info[6]);
                                    }
                                    byte X = byte.Parse(info[1]);
                                    byte Y = byte.Parse(info[2]);
                                    byte rot = byte.Parse(info[3]);
                                    
                                    if (X > Instance.Config.Vaulter[x].Width || Y > Instance.Config.Vaulter[x].Height)
                                    {
                                        byte px;
                                        byte py;
                                        bool failed = !vaultItems.tryFindSpace(X, Y, out px, out py, out rot);
                                        if (!failed) { vaultItems.addItem(px, py, rot, ite); }
                                        else
                                        {
                                            ItemManager.dropItem(ite, player.transform.position, true, true, true);
                                        }
                                    }
                                    else
                                    {
                                        vaultItems.addItem(X, Y, rot, ite);
                                    }
                                }
                            }
                            catch (System.Exception e) { Instance.Logger.LogError(cont[i] + "\n" + e.StackTrace); }
                        }
                    }
                    catch (System.Exception e) { 
                        Instance.Logger.LogError(SVault+"\n"+e.StackTrace);
                    }
                }
                
                VaultItems[player] = vaultItems;
                vaultCurrent[player] = x;
                
                // Update inventory on main thread
                player.inventory.updateItems((byte)(player.movement.getVehicle() != null ? Instance.Config.AllowVehicle : 7), vaultItems);
                player.inventory.sendStorage();
            }
            else
            {
                Instance.Logger.LogWarning("Invalid vault requested.");
            }
            
            player.equipment.dequip();
        }

        public void SavePlayer(Player player, bool a = false)
        {
            if (VaultItems.TryGetValue(player, out Items _Items))
            {
                string res = "";
                for (byte i = 0; i < _Items.getItemCount(); i++)
                {
                    ItemJar it = _Items.getItem(i);
                    res += (i == 0 ? "" : ",") + it.item.id + "." + it.x + "." + it.y + "." + it.rot + "." + it.item.amount + "." + it.item.durability + "." + it.item.quality;
                }
                try { 
                    File.WriteAllText(Path.Combine(Directory, "vaults", Config.Vaulter[vaultCurrent[player]].Name, player.channel.owner.playerID.steamID.ToString()), res); 
                } catch (System.Exception e) { 
                    Logger.LogError($"{vaultCurrent[player]}: {player.channel.owner.playerID.characterName}\n{e.StackTrace}"); 
                }
                
                player.inventory.updateItems((byte)(player.movement.getVehicle() != null ? Config.AllowVehicle : 7), null);
                player.inventory.sendStorage();
                player.inventory.closeStorageAndNotifyClient();
                
                vaultCurrent.Remove(player);
                VaultItems.Remove(player);
            }
        }
    }
}
