using UEssentialsOpenMod.Extensions;
using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Commands;
using OpenMod.API.Ioc;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;

namespace UEssentialsOpenMod.Services
{
    [ServiceImplementation(Lifetime = Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
    public class HintService : IHintService
    {
        private readonly IConfiguration m_Configuration;

        public HintService(IConfiguration configuration)
        {
            m_Configuration = configuration;
        }

        public async UniTask SendHintAsync(ICommandActor actor, string message)
        {
            if (actor is UnturnedUser user)
            {
                await SendHintAsync(user.Player, message);
            }
            else
            {
                await actor.PrintMessageAsync(message);
            }
        }

        public async UniTask SendHintAsync(UnturnedPlayer player, string message)
        {
            await UniTask.SwitchToMainThread();
            SendHint(player, message);
        }

        public void SendHint(UnturnedPlayer player, string message)
        {
            SendHint(player.Player, message);
        }

        public void SendHint(Player player, string message)
        {
            var enabled = m_Configuration.GetValue<bool>("Hints:Enabled", true);
            if (!enabled)
            {
                ChatManager.serverSendMessage(message, UnityEngine.Color.white, null, player.channel.owner, EChatMode.SAY, null, true);
                return;
            }

            var fontSize = m_Configuration.GetValue<int>("Hints:FontSize", 20);
            var duration = m_Configuration.GetValue<float>("Hints:Duration", 3.0f);

            // Обработка переносов строк и длинных сообщений
            var formattedMessage = $"<size={fontSize}>{message}</size>";

            player.ServerShowHint(formattedMessage, duration);
        }

        public async UniTask BroadcastHintAsync(string message)
        {
            await UniTask.SwitchToMainThread();
            foreach (var steamPlayer in Provider.clients)
            {
                if (steamPlayer != null && steamPlayer.player != null)
                {
                    this.SendHint((Player)steamPlayer.player, message);
                }
            }
        }
    }
}
