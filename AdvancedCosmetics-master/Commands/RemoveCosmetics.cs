using System;
using System.Drawing;
using System.Linq;
using Cysharp.Threading.Tasks;
using Feli.OpenMod.AdvancedCosmetics.API.Services;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using Steamworks;
using SDG.Unturned;
using Feli.OpenMod.AdvancedCosmetics.Helpers;
using Feli.OpenMod.AdvancedCosmetics.Models;

namespace Feli.OpenMod.AdvancedCosmetics.Commands
{
    [Command("removecosmetics")]
    [CommandDescription("Removes all your custom cosmetics")]
    [CommandSyntax("[--force (reconnects you to the server if instant update fails)]")]
    [CommandActor(typeof(UnturnedUser))]
    public class RemoveCosmetics : UnturnedCommand
    {
        private readonly IPlayerCosmeticsStore _playerCosmeticsStore;
        private readonly IStringLocalizer _stringLocalizer;
        private readonly ILogger<RemoveCosmetics> _logger;

        public RemoveCosmetics(
            IStringLocalizer stringLocalizer,
            IPlayerCosmeticsStore playerCosmeticsStore,
            ILogger<RemoveCosmetics> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _playerCosmeticsStore = playerCosmeticsStore;
            _stringLocalizer = stringLocalizer;
            _logger = logger;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = (UnturnedUser) Context.Actor;

            var cosmetics = _playerCosmeticsStore.GetOrAddCosmetics(user.SteamId.m_SteamID);
            
            cosmetics.Shirt = 0;
            cosmetics.Pants = 0;
            cosmetics.Hat = 0;
            cosmetics.Backpack = 0;
            cosmetics.Vest = 0;
            cosmetics.Mask = 0;
            cosmetics.Glasses = 0;
            cosmetics.SkinItems.Clear();

            await _playerCosmeticsStore.SaveAsync();

            await UniTask.SwitchToMainThread();

            if (Context.Parameters.Any(x => x == "--force"))
            {
                var port = Provider.GetServerConnectionPort();
                _logger.LogInformation($"Force reconnect requested for {user.DisplayName} ({user.SteamId}) to remove cosmetics.");

                // Send relay command
                var sendRelayMethod = typeof(Player).GetMethod("sendRelayToServer", new[] { typeof(CSteamID), typeof(string), typeof(bool) });
                if (sendRelayMethod != null && Provider.server != CSteamID.Nil)
                {
                    _logger.LogDebug($"Relaying via SteamID: {Provider.server}");
                    sendRelayMethod.Invoke(user.Player.Player, new object[] { Provider.server, Provider.serverPassword ?? "", false });
                }
                else
                {
                    _logger.LogDebug($"Relaying via IP: {Provider.ip}:{port}");
                    user.Player.Player.sendRelayToServer(Provider.ip, port, Provider.serverPassword ?? "", false);
                }

                // Small delay to ensure packet is sent, then kick to clear session immediately
                await UniTask.Delay(2500);
                
                if (user.Player.Player != null)
                {
                    _logger.LogInformation($"Kicking {user.DisplayName} to clear session for reconnect.");
                    Provider.kick(user.SteamId, "Cosmetics removed! Reconnecting...");
                }
            }
            else
            {
                // Try instant update first
                _logger.LogInformation($"Instant update (removal) requested for {user.DisplayName} ({user.SteamId}).");
                var econInfoDict = CosmeticUpdater.GetEconInfo();
                CosmeticUpdater.RefreshPlayerVisuals(user.Player.Player, cosmetics, econInfoDict);

                await user.PrintMessageAsync(_stringLocalizer["RemoveCosmetics:Success"]);
            }
        }
    }
}