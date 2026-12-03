using System;
using System.Linq;
using System.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.API.Commands;
using Microsoft.Extensions.Configuration;
using Cysharp.Threading.Tasks;

namespace ServerRulesHint.Commands
{
    [Command("rules")]
    [CommandDescription("Показывает правила сервера")]
    [CommandAlias("правила")]
    public class CommandRules : OpenMod.Core.Commands.Command
    {
        private readonly IConfiguration m_Configuration;

        public CommandRules(IServiceProvider serviceProvider, IConfiguration configuration) : base(serviceProvider)
        {
            m_Configuration = configuration;
        }

        protected override async Task OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                throw new CommandWrongUsageException("Эта команда только для игроков!");
            }

            var rulesText = m_Configuration.GetValue<string>("RulesText");
            var durationPerChunk = m_Configuration.GetValue<float>("DurationPerChunk", 3.0f);
            var fontSize = m_Configuration.GetValue<int>("FontSize", 14);
            var linesPerChunk = m_Configuration.GetValue<int>("LinesPerChunk", 2);

            if (string.IsNullOrEmpty(rulesText))
            {
                await Context.Actor.PrintMessageAsync("Правила еще не настроены!");
                return;
            }

            // Разделяем текст на строки, учитывая разные варианты переноса
            var allLines = rulesText.Replace("\\n", "\n").Split(new[] { '\n' }, StringSplitOptions.None);

            for (int i = 0; i < allLines.Length; i += linesPerChunk)
            {
                // Берем кусок строк
                var chunk = allLines.Skip(i).Take(linesPerChunk);
                var chunkText = string.Join("\n", chunk);
                var finalMessage = $"<size={fontSize}>{chunkText}</size>";

                await UniTask.SwitchToMainThread();
                user.Player.Player.ServerShowHint(finalMessage, durationPerChunk);

                // Ждем перед показом следующего куска
                // Используем задержку чуть меньше или равную времени показа
                await UniTask.Delay(TimeSpan.FromSeconds(durationPerChunk));
            }
        }
    }
}
