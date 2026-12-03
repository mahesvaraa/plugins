using System;
using System.Linq;
using System.Threading.Tasks;
using AdvancedTradePlugin;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;
using Command = OpenMod.Core.Commands.Command;

namespace TradePlugin.Commands
{
    [Command("trade")]
    [CommandSyntax("<player_name|accept|decline|cancel> [player_name]")]
    [CommandDescription("Trade system - send requests or manage trades")]
    public class TradeCommand : Command
    {
        public TradeCommand(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async Task OnExecuteAsync()
        {
            var uUser = Context.Actor as UnturnedUser;
            if (uUser == null)
            {
                await PrintAsync("Only players can run this command.");
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                await PrintAsync("Usage: /trade <player_name|accept|decline|cancel>");
                return;
            }

            await UniTask.SwitchToMainThread();
            
            var steamPlayer = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == uUser.SteamId.m_SteamID);
            if (steamPlayer == null)
            {
                await PrintAsync("Player not found!");
                return;
            }

            var action = (await Context.Parameters.GetAsync<string>(0)).ToLowerInvariant();

            switch (action)
            {
                case "accept":
                    AdvancedTradePlugin.AdvancedTradePlugin.Instance.HandleAcceptCommand(steamPlayer);
                    break;

                case "decline":
                    AdvancedTradePlugin.AdvancedTradePlugin.Instance.HandleDeclineCommand(steamPlayer);
                    break;

                case "cancel":
                    AdvancedTradePlugin.AdvancedTradePlugin.Instance.HandleCancelCommand(steamPlayer);
                    break;

                default:
                    // Treat as player name for trade request
                    if (Context.Parameters.Count >= 1)
                    {
                        var targetPlayerName = string.Join(" ", Context.Parameters.Select(p => p.ToString()));
                        AdvancedTradePlugin.AdvancedTradePlugin.Instance.HandleTradeCommand(steamPlayer, targetPlayerName);
                    }
                    else
                    {
                        await PrintAsync("Usage: /trade <player_name|accept|decline|cancel>");
                    }
                    break;
            }
        }
    }
}
