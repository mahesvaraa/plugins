using System;
using System.Collections.Generic;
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
using SDG.Provider;
using SDG.Unturned;
using Feli.OpenMod.AdvancedCosmetics.Helpers;

namespace Feli.OpenMod.AdvancedCosmetics.Commands
{
    [Command("customcosmetic")]
    [CommandDescription("Sets your custom cosmetics")]
    [CommandSyntax("<cosmeticId> | <cosmeticName> [--force (reconnects you to the server if instant update fails)]")]
    [CommandActor(typeof(UnturnedUser))]
    public class CustomCosmetic : UnturnedCommand
    {
        private readonly IPlayerCosmeticsStore _playerCosmeticsStore;
        private readonly IStringLocalizer _stringLocalizer;
        private readonly ILogger<CustomCosmetic> _logger;
        
        public CustomCosmetic(
            IStringLocalizer stringLocalizer,
            IPlayerCosmeticsStore playerCosmeticsStore,
            ILogger<CustomCosmetic> logger,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _playerCosmeticsStore = playerCosmeticsStore;
            _stringLocalizer = stringLocalizer;
            _logger = logger;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = (UnturnedUser) Context.Actor;
            
            if (Context.Parameters.Length < 1)
                throw new CommandWrongUsageException(Context);

            var search = await Context.Parameters.GetAsync<string>(0);

            var econInfoDict = CosmeticUpdater.GetEconInfo();

            if (econInfoDict == null)
            {
                _logger.LogWarning("Could not access economy information.");
                throw new UserFriendlyException("Could not access economy information. Please try again later.");
            }

            var econInfos = econInfoDict.Values;
            
            var cosmetic = int.TryParse(search, out int searchId) ? econInfos.FirstOrDefault(x => x.itemdefid == searchId) : econInfos.FirstOrDefault(x => x.name.ToLower().Contains(search.ToLower()));

            if (cosmetic == null)
                throw new UserFriendlyException(_stringLocalizer["CustomCosmetic:NotFound", new
                {
                    Name = search
                }]);

            var cosmetics = _playerCosmeticsStore.GetOrAddCosmetics(user.SteamId.m_SteamID);
            
            cosmetics.AddCosmetic(cosmetic, econInfoDict);

            await _playerCosmeticsStore.SaveAsync();

            await UniTask.SwitchToMainThread();

            if (Context.Parameters.Any(x => x == "--force"))
            {
                var port = Provider.GetServerConnectionPort();
                _logger.LogInformation($"Force reconnect requested for {user.DisplayName} ({user.SteamId}).");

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
                await UniTask.Delay(500);
                
                if (user.Player.Player != null)
                {
                    _logger.LogInformation($"Kicking {user.DisplayName} to clear session for reconnect.");
                    Provider.kick(user.SteamId, "Cosmetics updated! Reconnecting...");
                }
            }
            else
            {
                // Try instant update first
                _logger.LogInformation($"Instant update requested for {user.DisplayName} ({user.SteamId}).");
                CosmeticUpdater.RefreshPlayerVisuals(user.Player.Player, cosmetics, econInfoDict);

                await user.PrintMessageAsync(_stringLocalizer["CustomCosmetic:Success", new
                {
                    Name = cosmetic.name
                }]);
            }
        }
    }
}