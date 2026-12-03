using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using UnturnedMasterControl.Database;
using UnturnedMasterControl.Models;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.Commands
{
    [Command("resource")]
    [CommandDescription("Control resource parameters")]
    [CommandSyntax("<parameter> <value>")]
    public class ResourceCommand : MasterControlCommand
    {
        private readonly IResourceService _resourceService;
        private readonly IUndoService _undoService;

        public ResourceCommand(
            IResourceService resourceService,
            IUndoService undoService,
            IConfigService configService,
            IDatabaseService databaseService,
            IStringLocalizer stringLocalizer,
            ILoggingService loggingService,
            IValidationService validationService,
            ISecurityService securityService,
            IPerformanceMonitor performanceMonitor,
            IServiceProvider serviceProvider) : base(configService, databaseService, stringLocalizer, loggingService, validationService, securityService, performanceMonitor, serviceProvider)
        {
            _resourceService = resourceService;
            _undoService = undoService;
        }

        protected override string Category => "Resource";

        protected override string GetParameterDescription(string parameter)
        {
            return parameter switch
            {
                "drop_multiplier" => "Multiplier for amount of items dropped from resources",
                "harvest_speed" => "Multiplier for resource harvesting speed",
                "*" => "Update all parameters at once",
                _ => base.GetParameterDescription(parameter)
            };
        }

        public override async Task<System.Collections.Generic.IEnumerable<string>> GetSuggestionsAsync(ICommandContext context, string[] parameters)
        {
            var suggestions = new System.Collections.Generic.List<string>();
            if (parameters.Length == 1)
            {
                suggestions.Add("drop_multiplier");
                suggestions.Add("harvest_speed");
                suggestions.Add("*");
            }
            return await Task.FromResult(suggestions);
        }

        protected override async UniTask ExecuteCommandAsync()
        {
            PerformanceMonitor.StartTracking("ResourceCommand");
            try
            {
                if (!await SecurityService.HasAccessAsync(Context.Actor, Category))
                {
                    SendMessage(Context, "commands:errors:no_permission");
                    return;
                }

                if (Context.Parameters.Count < 2)
                {
                    throw new CommandWrongUsageException(Context);
                }

                string parameter = Context.Parameters[0].ToLower();
                string valueStr = Context.Parameters[1];

                if (!float.TryParse(valueStr, out float value))
                {
                    SendMessage(Context, "commands:errors:invalid_value", parameter);
                    return;
                }

                if (!ValidationService.Validate(Category, parameter, value, out string validationMessage))
                {
                    await Context.Actor.PrintMessageAsync(validationMessage);
                    return;
                }

                string targetMap = null;
                if (Context.Parameters.Count > 2 && Context.Parameters[2].ToLower() == "map")
                {
                    targetMap = CurrentMap;
                }

                var settings = ConfigService.GetConfig<ResourceSettings>(Category, targetMap);
                bool success = false;

                if (parameter == "*")
                {
                    await ConfigService.SaveChangeAsync(Category, "drop_multiplier", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "harvest_speed", valueStr, targetMap);
                    success = true;
                    parameter = "all";
                }
                else
                {
                    switch (parameter)
                    {
                        case "drop_multiplier":
                        case "harvest_speed":
                            await ConfigService.SaveChangeAsync(Category, parameter, valueStr, targetMap);
                            success = true;
                            break;
                        default:
                            SendMessage(Context, "commands:errors:invalid_parameter", parameter);
                            return;
                    }
                }

                if (success)
                {
                    _resourceService.ApplySettings();
                    await LogActionAsync(Context, parameter, valueStr);
                    SendMessage(Context, "commands:success:parameter_updated", parameter, valueStr, targetMap ?? "global");

                    if (parameter == "all")
                    {
                        var oldDrop = settings.DropAmountMultiplier;
                        var oldSpeed = settings.HarvestSpeedMultiplier;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, "drop_multiplier", oldDrop.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "harvest_speed", oldSpeed.ToString(), targetMap);
                            _resourceService.ApplySettings();
                        });
                    }
                    else
                    {
                        float oldVal = 0;
                        switch (parameter)
                        {
                            case "drop_multiplier": oldVal = settings.DropAmountMultiplier; break;
                            case "harvest_speed": oldVal = settings.HarvestSpeedMultiplier; break;
                        }
                        string p = parameter;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, p, oldVal.ToString(), targetMap);
                            _resourceService.ApplySettings();
                        });
                    }
                }
            }
            finally
            {
                PerformanceMonitor.StopTracking("ResourceCommand");
            }
        }
    }
}
