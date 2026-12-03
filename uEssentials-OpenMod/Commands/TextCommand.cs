#nullable enable
using UEssentialsOpenMod.Extensions;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using OpenMod.API.Users;
using SDG.Unturned;
using UnityEngine;
using System.Collections.Generic;
using OpenMod.Core.Ioc;
using UEssentialsOpenMod.Configuration;
using OpenMod.Core.Console;

namespace UEssentialsOpenMod.Commands
{
    [DontAutoRegister]
    public class TextCommand : UnturnedCommand
    {
        public TextCommandData CommandData { get; }
        private readonly ILogger<TextCommand> m_Logger;
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly ICommandExecutor m_CommandExecutor;
        private readonly IConsoleActorAccessor m_ConsoleActorAccessor;
        private readonly List<TextEntry> m_Texts;
        private readonly List<CommandEntry> m_Commands;

        public TextCommand(
            TextCommandData commandData,
            ILogger<TextCommand> logger,
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            ICommandExecutor commandExecutor,
            IConsoleActorAccessor consoleActorAccessor,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            CommandData = commandData;
            m_Logger = logger;
            m_StringLocalizer = stringLocalizer;
            m_CommandExecutor = commandExecutor;
            m_ConsoleActorAccessor = consoleActorAccessor;

            m_Texts = new List<TextEntry>();
            m_Commands = new List<CommandEntry>();

            foreach (var txt in commandData.Text)
            {
                if (txt.StartsWith("console_execute:"))
                {
                    m_Commands.Add(new CommandEntry
                    {
                        IsConsoleExecutor = true,
                        Command = txt.Substring(16)
                    });
                    continue;
                }
                if (txt.StartsWith("execute:"))
                {
                    m_Commands.Add(new CommandEntry
                    {
                        IsConsoleExecutor = false,
                        Command = txt.Substring(8)
                    });
                    continue;
                }
                m_Texts.Add(new TextEntry { Text = txt, Color = Color.white });
            }
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();
            foreach (var entry in m_Texts)
            {
                var processedText = ReplaceVariables(entry.Text, Context.Actor);
                var translatedText = m_StringLocalizer[processedText, Context.Actor.DisplayName];
                
                var drawingColor = System.Drawing.Color.FromArgb(
                    (int)(entry.Color.a * 255),
                    (int)(entry.Color.r * 255),
                    (int)(entry.Color.g * 255),
                    (int)(entry.Color.b * 255));

                await Context.Actor.PrintHintAsync(translatedText, drawingColor);
            }

            foreach (var entry in m_Commands)
            {
                var commandToExecute = ReplaceVariables(entry.Command, Context.Actor);
                var args = commandToExecute.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (args.Length == 0) continue;

                var command = args[0];
                var commandArgs = args.Skip(1).ToArray();

                if (entry.IsConsoleExecutor)
                {
                    m_Logger.LogInformation($"Executing console command: {commandToExecute}");
                    await m_CommandExecutor.ExecuteAsync(
                        m_ConsoleActorAccessor.Actor,
                        commandArgs,
                        command);
                }
                else
                {
                    m_Logger.LogInformation($"Executing command as sender: {commandToExecute}");
                    await m_CommandExecutor.ExecuteAsync(
                        Context.Actor,
                        commandArgs,
                        command);
                }
            }
        }

        private string ReplaceVariables(string text, ICommandActor actor)
        {
            return text.Replace("%sender%", actor.DisplayName);
        }

        private class TextEntry
        {
            public string Text { get; set; } = string.Empty;
            public Color Color { get; set; }
        }

        private class CommandEntry
        {
            public bool IsConsoleExecutor { get; set; }
            public string Command { get; set; } = string.Empty;
        }
    }
}



