using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using UnturnedMasterControl.Database;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.Commands
{
    public abstract class MasterControlCommand : UnturnedCommand
    {
        protected readonly IConfigService ConfigService;
        protected readonly IDatabaseService DatabaseService;
        protected readonly IStringLocalizer Localizer;
        protected readonly ILoggingService LoggingService;
        protected readonly IValidationService ValidationService;
        protected readonly ISecurityService SecurityService;
        protected readonly IPerformanceMonitor PerformanceMonitor;

        protected MasterControlCommand(
            IConfigService configService,
            IDatabaseService databaseService,
            IStringLocalizer stringLocalizer,
            ILoggingService loggingService,
            IValidationService validationService,
            ISecurityService securityService,
            IPerformanceMonitor performanceMonitor,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            ConfigService = configService;
            DatabaseService = databaseService;
            Localizer = stringLocalizer;
            LoggingService = loggingService;
            ValidationService = validationService;
            SecurityService = securityService;
            PerformanceMonitor = performanceMonitor;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count > 0 && Context.Parameters[0].ToLower() == "help")
            {
                await ShowHelpAsync();
                return;
            }
            await ExecuteCommandAsync();
        }

        protected abstract UniTask ExecuteCommandAsync();

        protected virtual async UniTask ShowHelpAsync()
        {
            var suggestions = await GetSuggestionsAsync(Context, Array.Empty<string>());
            
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine($"--- Help for {Category} ---");
            sb.AppendLine($"Usage: /{Category.ToLower()} <parameter> <value> [map]");
            sb.AppendLine("Available parameters:");
            foreach (var s in suggestions)
            {
                sb.AppendLine($"- {s}: {GetParameterDescription(s)}");
            }
            sb.AppendLine("Add 'map' at the end to apply to the current map only.");
            sb.AppendLine("Use '*' as parameter to update all values at once.");

            await Context.Actor.PrintMessageAsync(sb.ToString());
        }

        protected virtual string GetParameterDescription(string parameter)
        {
            return "No description available.";
        }
        protected abstract string Category { get; }

        public virtual async Task<IEnumerable<string>> GetSuggestionsAsync(ICommandContext context, string[] parameters)
        {
            return await Task.FromResult(new List<string>());
        }

        protected async UniTask LogActionAsync(ICommandContext context, string parameter, string value)
        {
            string adminId = context.Actor.Id;
            string commandText = context.CommandRegistration.Name + " " + string.Join(" ", context.Parameters);
            
            // Database log
            await DatabaseService.LogActionAsync(adminId, commandText);

            // File log
            LoggingService.Log($"Admin {adminId} executed: {commandText}");
        }

        protected void SendMessage(ICommandContext context, string translationKey, params object[] args)
        {
            if (translationKey == "commands:help")
            {
                context.Actor.PrintMessageAsync(args[0].ToString());
                return;
            }
            context.Actor.PrintMessageAsync(Localizer[translationKey, args]);
        }

        protected string CurrentMap => SDG.Unturned.Provider.map;
    }
}
