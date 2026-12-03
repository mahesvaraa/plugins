using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Unturned.Players;
using System.Drawing;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Extensions
{
    public static class ActorExtensions
    {
        public static async UniTask PrintHintAsync(this ICommandActor actor, string message)
        {
            if (UEssentialsHints.HintService != null)
                await UEssentialsHints.HintService.SendHintAsync(actor, message);
            else
                await actor.PrintMessageAsync(message);
        }

        public static async UniTask PrintHintAsync(this ICommandActor actor, string message, Color color)
        {
            // Пока игнорируем цвет для Hint, так как он задается через теги в translations
            await actor.PrintHintAsync(message);
        }

        public static async UniTask PrintHintAsync(this UnturnedPlayer player, string message)
        {
            if (UEssentialsHints.HintService != null)
                await UEssentialsHints.HintService.SendHintAsync(player, message);
            else
                await player.PrintMessageAsync(message);
        }

        public static async UniTask PrintHintAsync(this UnturnedPlayer player, string message, Color color)
        {
            await player.PrintHintAsync(message);
        }
    }
}
