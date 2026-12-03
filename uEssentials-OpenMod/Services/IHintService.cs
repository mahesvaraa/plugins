using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Unturned.Players;
using SDG.Unturned;

namespace UEssentialsOpenMod.Services
{
    public interface IHintService
    {
        UniTask SendHintAsync(ICommandActor actor, string message);
        UniTask SendHintAsync(UnturnedPlayer player, string message);
        void SendHint(UnturnedPlayer player, string message);
        void SendHint(Player player, string message);
        UniTask BroadcastHintAsync(string message);
    }
}
