using System;
using System.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Commands;
using SDG.Unturned;
using Cysharp.Threading.Tasks;

namespace ServerRulesHint.Commands
{
    [Command("showui")]
    [CommandDescription("Показывает стандартное UI сообщение")]
    [CommandSyntax("<тип_сообщения>")]
    public class CommandUIMessage : OpenMod.Core.Commands.Command
    {
        public CommandUIMessage(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async Task OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                throw new CommandWrongUsageException("Эта команда только для игроков!");
            }

            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException("Использование: /showui <тип_сообщения> (например, SAFEZONE_ON, MOON_ON, WAVE_ON)");
            }

            if (!Enum.TryParse<EPlayerMessage>(Context.Parameters[0].ToString(), true, out var messageType))
            {
                await Context.Actor.PrintMessageAsync($"Неверный тип сообщения! Доступные типы можно найти в EPlayerMessage (например: SAFEZONE_ON, MOON_ON, EXPERIENCE, WAVE_ON)");
                return;
            }

            await UniTask.SwitchToMainThread();
            user.Player.Player.sendMessage(messageType);
        }
    }
}
