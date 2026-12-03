using System;
using System.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Commands;
using Cysharp.Threading.Tasks;

namespace ServerRulesHint.Commands
{
    [Command("showach")]
    [CommandDescription("Показывает всплывающее окно достижения")]
    [CommandSyntax("<id_достижения>")]
    public class CommandAchievement : OpenMod.Core.Commands.Command
    {
        public CommandAchievement(IServiceProvider serviceProvider) : base(serviceProvider)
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
                throw new CommandWrongUsageException("Использование: /showach <id_достижения> (например, 1_1 или любое другое)");
            }

            string achievementId = Context.Parameters[0].ToString();

            await UniTask.SwitchToMainThread();
            user.Player.Player.sendAchievementUnlocked(achievementId);
        }
    }
}
