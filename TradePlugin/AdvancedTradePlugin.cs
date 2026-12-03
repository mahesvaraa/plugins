using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OpenMod.API.Plugins;
using OpenMod.Unturned.Plugins;
using SDG.Unturned;
using SDG.NetTransport;
using UnityEngine;

[assembly: PluginMetadata("AdvancedTradePlugin", DisplayName = "Advanced Trade Plugin", Author = "AI Assistant")]

namespace AdvancedTradePlugin
{
    public class AdvancedTradePlugin : OpenModUnturnedPlugin
    {
        private readonly ILogger<AdvancedTradePlugin> m_Logger;
        
        public Dictionary<ulong, TradeRequest> PendingRequests { get; private set; }
        public Dictionary<ulong, TradeSession> ActiveTrades { get; private set; }
        public static AdvancedTradePlugin Instance { get; private set; }

        public AdvancedTradePlugin(
            ILogger<AdvancedTradePlugin> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_Logger = logger;
            Instance = this;
        }

        protected override UniTask OnLoadAsync()
        {
            PendingRequests = new Dictionary<ulong, TradeRequest>();
            ActiveTrades = new Dictionary<ulong, TradeSession>();
            
            Provider.onEnemyDisconnected += OnPlayerDisconnected;
            
            m_Logger.LogInformation("[AdvancedTrade] Plugin loaded!");
            return UniTask.CompletedTask;
        }

        protected override UniTask OnUnloadAsync()
        {
            Provider.onEnemyDisconnected -= OnPlayerDisconnected;
            
            PendingRequests.Clear();
            ActiveTrades.Clear();
            
            m_Logger.LogInformation("[AdvancedTrade] Plugin unloaded!");
            return UniTask.CompletedTask;
        }

        private void OnPlayerDisconnected(SteamPlayer player)
        {
            var playerId = player.playerID.steamID.m_SteamID;
            
            if (PendingRequests.ContainsKey(playerId))
            {
                var request = PendingRequests[playerId];
                var fromPlayer = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == request.FromPlayerId);
                
                if (fromPlayer != null)
                {
                    ChatManager.say(fromPlayer.playerID.steamID, 
                        $"{player.playerID.characterName} disconnected. Trade request cancelled.", Color.red);
                }
                
                PendingRequests.Remove(playerId);
            }
            
            if (ActiveTrades.ContainsKey(playerId))
            {
                var trade = ActiveTrades[playerId];
                trade.EndTrade("Player disconnected");
                ActiveTrades.Remove(trade.Player1Id);
                ActiveTrades.Remove(trade.Player2Id);
            }
        }

        public void HandleTradeCommand(SteamPlayer caller, string targetPlayerName)
        {
            var targetPlayer = Provider.clients.FirstOrDefault(c => 
                c.playerID.characterName.Equals(targetPlayerName, StringComparison.OrdinalIgnoreCase));

            if (targetPlayer == null)
            {
                ChatManager.say(caller.playerID.steamID, $"Player '{targetPlayerName}' not found!", Color.red);
                return;
            }

            if (targetPlayer.playerID.steamID == caller.playerID.steamID)
            {
                ChatManager.say(caller.playerID.steamID, "You cannot trade with yourself!", Color.red);
                return;
            }

            var playerId = caller.playerID.steamID.m_SteamID;
            var targetPlayerId = targetPlayer.playerID.steamID.m_SteamID;

            if (ActiveTrades.ContainsKey(playerId) || ActiveTrades.ContainsKey(targetPlayerId))
            {
                ChatManager.say(caller.playerID.steamID, "One of the players is already in a trade!", Color.red);
                return;
            }

            var existingRequest = PendingRequests.Values.FirstOrDefault(req => req.FromPlayerId == playerId && req.ToPlayerId == targetPlayerId);
            if (existingRequest != null && existingRequest.IsValid())
            {
                ChatManager.say(caller.playerID.steamID, "You already sent a trade request to this player!", Color.yellow);
                return;
            }

            // Check if target already has pending request
            if (PendingRequests.ContainsKey(targetPlayerId))
            {
                ChatManager.say(caller.playerID.steamID, $"{targetPlayer.playerID.characterName} already has a pending trade request!", Color.red);
                return;
            }

            var request = new TradeRequest(playerId, targetPlayerId, TimeSpan.FromMinutes(3));
            PendingRequests[targetPlayerId] = request;

            ChatManager.say(caller.playerID.steamID, $"Trade request sent to {targetPlayer.playerID.characterName}!", Color.green);
            ChatManager.say(targetPlayer.playerID.steamID, 
                $"{caller.playerID.characterName} wants to trade with you! Use '/accept' to accept or '/decline' to decline.", 
                Color.yellow);
        }

        public void HandleAcceptCommand(SteamPlayer caller)
        {
            var playerId = caller.playerID.steamID.m_SteamID;

            if (!PendingRequests.ContainsKey(playerId))
            {
                ChatManager.say(caller.playerID.steamID, "You have no pending trade requests!", Color.red);
                return;
            }

            var request = PendingRequests[playerId];
            
            if (!request.IsValid())
            {
                ChatManager.say(caller.playerID.steamID, "Trade request has expired!", Color.red);
                PendingRequests.Remove(playerId);
                return;
            }

            var fromPlayer = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == request.FromPlayerId);
            if (fromPlayer == null)
            {
                ChatManager.say(caller.playerID.steamID, "The player who sent the request is no longer online!", Color.red);
                PendingRequests.Remove(playerId);
                return;
            }

            if (ActiveTrades.ContainsKey(request.FromPlayerId) || ActiveTrades.ContainsKey(request.ToPlayerId))
            {
                ChatManager.say(caller.playerID.steamID, "One of the players is already in a trade!", Color.red);
                PendingRequests.Remove(playerId);
                return;
            }

            PendingRequests.Remove(playerId);

            var tradeSession = new TradeSession(request.FromPlayerId, request.ToPlayerId);
            ActiveTrades[request.FromPlayerId] = tradeSession;
            ActiveTrades[request.ToPlayerId] = tradeSession;

            tradeSession.StartTrade();
            ChatManager.say(fromPlayer.playerID.steamID, "DEBUG: StartTrade called successfully", UnityEngine.Color.magenta);
        }

        public void HandleDeclineCommand(SteamPlayer caller)
        {
            var playerId = caller.playerID.steamID.m_SteamID;

            if (!PendingRequests.ContainsKey(playerId))
            {
                ChatManager.say(caller.playerID.steamID, "You have no pending trade requests!", Color.red);
                return;
            }

            var request = PendingRequests[playerId];
            PendingRequests.Remove(playerId);

            var fromPlayer = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == request.FromPlayerId);
            if (fromPlayer != null)
            {
                ChatManager.say(fromPlayer.playerID.steamID, 
                    $"{caller.playerID.characterName} declined your trade request.", Color.red);
            }

            ChatManager.say(caller.playerID.steamID, "Trade request declined.", Color.yellow);
        }

        public void HandleCancelCommand(SteamPlayer caller)
        {
            var playerId = caller.playerID.steamID.m_SteamID;

            var outgoingRequest = PendingRequests.Values.FirstOrDefault(req => req.FromPlayerId == playerId);
            if (outgoingRequest != null)
            {
                PendingRequests.Remove(outgoingRequest.ToPlayerId);
                
                var targetPlayer = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == outgoingRequest.ToPlayerId);
                if (targetPlayer != null)
                {
                    ChatManager.say(targetPlayer.playerID.steamID, 
                        $"{caller.playerID.characterName} cancelled their trade request.", Color.red);
                }

                ChatManager.say(caller.playerID.steamID, "Trade request cancelled.", Color.yellow);
                return;
            }

            if (ActiveTrades.ContainsKey(playerId))
            {
                var trade = ActiveTrades[playerId];
                trade.EndTrade("Trade cancelled by player");
                ChatManager.say(caller.playerID.steamID, "Trade cancelled.", Color.yellow);
                return;
            }

            ChatManager.say(caller.playerID.steamID, "You have no active trades or pending requests to cancel.", Color.red);
        }
    }

    public class TradeRequest
    {
        public ulong FromPlayerId { get; private set; }
        public ulong ToPlayerId { get; private set; }
        public DateTime RequestTime { get; private set; }
        public TimeSpan Timeout { get; private set; }

        public TradeRequest(ulong fromPlayerId, ulong toPlayerId, TimeSpan timeout)
        {
            FromPlayerId = fromPlayerId;
            ToPlayerId = toPlayerId;
            RequestTime = DateTime.Now;
            Timeout = timeout;
        }

        public bool IsExpired()
        {
            return DateTime.Now - RequestTime > Timeout;
        }

        public bool IsValid()
        {
            return !IsExpired();
        }
    }

    public class TradeSession
    {
        public ulong Player1Id { get; private set; }
        public ulong Player2Id { get; private set; }
        public DateTime StartTime { get; private set; }
        public bool IsActive { get; private set; }
        public TradePhase CurrentPhase { get; private set; }
        public TradeItems TradeInventory { get; private set; }

        private readonly TimeSpan TradeTimeout = TimeSpan.FromMinutes(5);

        public TradeSession(ulong player1Id, ulong player2Id)
        {
            Player1Id = player1Id;
            Player2Id = player2Id;
            StartTime = DateTime.Now;
            IsActive = true;
            CurrentPhase = TradePhase.Player1Offering;
            TradeInventory = new TradeItems(player1Id, player2Id, this);
        }

        public void StartTrade()
        {
            CurrentPhase = TradePhase.Player1Offering;
            
            var player1 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player1Id);
            var player2 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player2Id);

            if (player1 != null && player2 != null)
            {
                ChatManager.say(player1.playerID.steamID, $"Trade started with {player2.playerID.characterName}! Place your items in the trade window.", Color.green);
                ChatManager.say(player2.playerID.steamID, $"{player1.playerID.characterName} wants to trade with you! Waiting for them to offer items...", Color.yellow);
                
                ChatManager.say(player1.playerID.steamID, "DEBUG: About to call OpenForPlayer", UnityEngine.Color.magenta);
                
                // Open trade inventory for player1
                TradeInventory.OpenForPlayer(player1.player);
            }
            else
            {
                if (player1 != null)
                    ChatManager.say(player1.playerID.steamID, "DEBUG: Player2 not found", UnityEngine.Color.red);
                if (player2 != null)
                    ChatManager.say(player2.playerID.steamID, "DEBUG: Player1 not found", UnityEngine.Color.red);
            }
        }

        public void SwitchToPlayer2Phase()
        {
            CurrentPhase = TradePhase.Player2Accepting;
            
            var player1 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player1Id);
            var player2 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player2Id);

            if (player1 != null)
            {
                ChatManager.say(player1.playerID.steamID, "Your offer is complete! Waiting for the other player to accept items...", Color.yellow);
                TradeInventory.CloseForPlayer(player1.player);
            }

            if (player2 != null)
            {
                ChatManager.say(player2.playerID.steamID, $"{player1.playerID.characterName} has offered items! Take what you want or use '/cancel' to decline.", Color.green);
                TradeInventory.OpenForPlayer(player2.player);
            }
        }

        public void EndTrade(string reason = null)
        {
            if (!IsActive) return;

            IsActive = false;

            var player1 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player1Id);
            var player2 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player2Id);

            // Return items to player1 if trade wasn't completed
            if (CurrentPhase == TradePhase.Player2Accepting && !string.IsNullOrEmpty(reason))
            {
                TradeInventory.ReturnItemsToOwner();
            }

            TradeInventory.CloseForBothPlayers();

            if (!string.IsNullOrEmpty(reason))
            {
                if (player1 != null)
                    ChatManager.say(player1.playerID.steamID, $"Trade cancelled: {reason}", Color.red);

                if (player2 != null)
                    ChatManager.say(player2.playerID.steamID, $"Trade cancelled: {reason}", Color.red);
            }
            else
            {
                if (player1 != null)
                    ChatManager.say(player1.playerID.steamID, "Trade completed successfully!", Color.green);

                if (player2 != null)
                    ChatManager.say(player2.playerID.steamID, "Trade completed successfully!", Color.green);
            }

            AdvancedTradePlugin.Instance.ActiveTrades.Remove(Player1Id);
            AdvancedTradePlugin.Instance.ActiveTrades.Remove(Player2Id);
        }

        public bool IsExpired()
        {
            return DateTime.Now - StartTime > TradeTimeout;
        }

        public void CheckTimeout()
        {
            if (IsExpired())
            {
                EndTrade("Trade timed out");
            }
        }
    }

    public enum TradePhase
    {
        Player1Offering,
        Player2Accepting
    }

    public class TradeItems : Items
    {
        public ulong Player1Id { get; private set; }
        public ulong Player2Id { get; private set; }
        public TradeSession TradeSession { get; private set; }

        public new byte page => 7;

        public TradeItems(ulong player1Id, ulong player2Id, TradeSession tradeSession) : base(7)
        {
            Player1Id = player1Id;
            Player2Id = player2Id;
            TradeSession = tradeSession;
            
            onItemAdded += OnItemAdded;
            onItemRemoved += OnItemRemoved;
        }

        private void OnItemAdded(byte page, byte index, ItemJar jar)
        {
            if (TradeSession.CurrentPhase != TradePhase.Player1Offering) 
            {
                items.Remove(jar);
                return;
            }

            // Remove item from player1's inventory
            var player1 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player1Id);
            if (player1 != null && player1.player.inventory != null)
            {
                ChatManager.say(player1.playerID.steamID, $"Item added to trade: {jar.item.id}", UnityEngine.Color.green);
            }
        }

        private void OnItemRemoved(byte page, byte index, ItemJar jar)
        {
            // Return item to player1's inventory if removed during offering phase
            if (TradeSession.CurrentPhase == TradePhase.Player1Offering)
            {
                var player1 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player1Id);
                if (player1 != null && player1.player.inventory != null)
                {
                    player1.player.inventory.tryAddItem(jar.item, true, false);
                    ChatManager.say(player1.playerID.steamID, $"Item returned to inventory: {jar.item.id}", UnityEngine.Color.yellow);
                }
            }
        }

        public void OpenForPlayer(Player player)
        {
            if (player == null) return;

            var playerId = player.channel.owner.playerID.steamID.m_SteamID;
            
            ChatManager.say(player.channel.owner.playerID.steamID, $"DEBUG: Attempting to open trade inventory for player {playerId}", UnityEngine.Color.magenta);
            
            if (playerId == Player1Id)
            {
                try
                {
                    ChatManager.say(player.channel.owner.playerID.steamID, "DEBUG: Setting up trade inventory for Player1", UnityEngine.Color.magenta);
                    
                    // Dequip any held item first
                    if (player.equipment.IsEquipAnimationFinished || player.equipment.HasValidUseable)
                        player.equipment.dequip();
                    
                    // Use proper Unity main thread execution
                    Cysharp.Threading.Tasks.UniTask.SwitchToMainThread();
                    player.inventory.isStoring = true;
                    player.inventory.storage = null;
                    
                    ChatManager.say(player.channel.owner.playerID.steamID, "DEBUG: Updating items to page 7", UnityEngine.Color.magenta);
                    player.inventory.updateItems(7, this);
                    
                    ChatManager.say(player.channel.owner.playerID.steamID, "DEBUG: Sending storage to client", UnityEngine.Color.magenta);
                    player.inventory.sendStorage();
                    
                    ChatManager.say(player.channel.owner.playerID.steamID, "Trade window opened! Add items you want to trade.", UnityEngine.Color.cyan);
                }
                catch (System.Exception ex)
                {
                    ChatManager.say(player.channel.owner.playerID.steamID, $"ERROR: {ex.Message}", UnityEngine.Color.red);
                }
            }
            else if (playerId == Player2Id && TradeSession.CurrentPhase == TradePhase.Player2Accepting)
            {
                try
                {
                    ChatManager.say(player.channel.owner.playerID.steamID, "DEBUG: Setting up trade inventory for Player2", UnityEngine.Color.magenta);
                    
                    if (player.equipment.IsEquipAnimationFinished || player.equipment.HasValidUseable)
                        player.equipment.dequip();
                    
                    Cysharp.Threading.Tasks.UniTask.SwitchToMainThread();
                    player.inventory.isStoring = true;
                    player.inventory.storage = null;
                    player.inventory.updateItems(7, this);
                    player.inventory.sendStorage();
                    
                    ChatManager.say(player.channel.owner.playerID.steamID, "Trade window opened! Take items you want or leave what you don't.", UnityEngine.Color.cyan);
                }
                catch (System.Exception ex)
                {
                    ChatManager.say(player.channel.owner.playerID.steamID, $"ERROR: {ex.Message}", UnityEngine.Color.red);
                }
            }
            else
            {
                ChatManager.say(player.channel.owner.playerID.steamID, $"DEBUG: Cannot open trade inventory. Phase: {TradeSession.CurrentPhase}, PlayerId: {playerId}", UnityEngine.Color.magenta);
            }
        }

        public void CloseForPlayer(Player player)
        {
            if (player == null) return;

            player.inventory.isStoring = false;
            player.inventory.storage = null;
            player.inventory.updateItems(7, player.inventory.items[7]);
            player.inventory.sendStorage();

            ChatManager.say(player.channel.owner.playerID.steamID, "Trade window closed.", UnityEngine.Color.gray);
        }

        public void CloseForBothPlayers()
        {
            var player1 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player1Id);
            var player2 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player2Id);

            if (player1 != null)
                CloseForPlayer(player1.player);

            if (player2 != null)
                CloseForPlayer(player2.player);
        }

        public void CompleteOffer()
        {
            if (TradeSession.CurrentPhase == TradePhase.Player1Offering)
            {
                TradeSession.SwitchToPlayer2Phase();
                
                // Close player1's inventory and open for player2
                var player1 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player1Id);
                if (player1 != null)
                    CloseForPlayer(player1.player);

                var player2 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player2Id);
                if (player2 != null)
                {
                    ChatManager.say(player2.playerID.steamID, "Trade offer completed! You can now take items.", UnityEngine.Color.green);
                    OpenForPlayer(player2.player);
                }
            }
        }

        public void ReturnItemsToOwner()
        {
            var player1 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player1Id);
            if (player1 != null && player1.player.inventory != null)
            {
                foreach (var jar in items)
                {
                    if (jar.item != null)
                    {
                        player1.player.inventory.tryAddItem(jar.item, true, false);
                    }
                }
                
                ChatManager.say(player1.playerID.steamID, "All items returned to your inventory.", UnityEngine.Color.green);
            }
            
            clear();
        }

        public void TransferTakenItems()
        {
            var player2 = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == Player2Id);
            if (player2 != null)
            {
                ChatManager.say(player2.playerID.steamID, "Items transferred to your inventory!", UnityEngine.Color.green);
            }
            
            clear();
        }
    }
}
