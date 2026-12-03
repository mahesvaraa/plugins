#nullable enable
using OpenMod.API.Ioc;
using System.Threading.Tasks;
using OpenMod.Unturned.Users;
using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Services
{
    [Service]
    public interface IPrivateMessageService
    {
        string? GetLastSenderId(UnturnedUser user);
        UniTask<bool> SendPrivateMessage(UnturnedUser sender, string targetPlayerName, string message);
        UniTask<bool> ReplyPrivateMessage(UnturnedUser sender, string message);
        bool ToggleSpyMode(string steamId);
        bool IsSpy(string steamId);
    }
}
