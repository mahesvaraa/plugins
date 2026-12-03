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
    [Command("environment")]
    [CommandDescription("Control environment parameters")]
    [CommandSyntax("<parameter> <value>")]
    public class EnvironmentCommand : MasterControlCommand
    {
        private readonly IEnvironmentService _environmentService;
        private readonly IUndoService _undoService;

        public EnvironmentCommand(
            IEnvironmentService environmentService,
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
            _environmentService = environmentService;
            _undoService = undoService;
        }

        protected override string Category => "Environment";

        protected override string GetParameterDescription(string parameter)
        {
            return parameter switch
            {
                "cycle" => "Duration of the day/night cycle in seconds",
                "weather" => "Intensity or duration of weather events",
                "*" => "Update all parameters at once",
                _ => base.GetParameterDescription(parameter)
            };
        }

        public override async Task<System.Collections.Generic.IEnumerable<string>> GetSuggestionsAsync(ICommandContext context, string[] parameters)
        {
            var suggestions = new System.Collections.Generic.List<string>();
            if (parameters.Length == 1)
            {
                suggestions.Add("cycle");
                suggestions.Add("weather");
                suggestions.Add("*");
            }
            return await Task.FromResult(suggestions);
        }

        protected override async UniTask ExecuteCommandAsync()
        {
            PerformanceMonitor.StartTracking("EnvironmentCommand");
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

                var settings = ConfigService.GetConfig<EnvironmentSettings>(Category, targetMap);
                bool success = false;

                if (parameter == "*")
                {
                    await ConfigService.SaveChangeAsync(Category, "cycle", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "weather", valueStr, targetMap);
                    success = true;
                    parameter = "all";
                }
                else
                {
                    switch (parameter)
                    {
                        case "cycle":
                        case "weather":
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
                    _environmentService.ApplySettings();
                    await LogActionAsync(Context, parameter, valueStr);
                    SendMessage(Context, "commands:success:parameter_updated", parameter, valueStr, targetMap ?? "global");

                    if (parameter == "all")
                    {
                        var oldCycle = settings.DayNightCycle;
                        var oldWeather = settings.WeatherIntensity;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, "cycle", oldCycle.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "weather", oldWeather.ToString(), targetMap);
                            _environmentService.ApplySettings();
                        });
                    }
                    else
                    {
                        float oldVal = 0;
                        switch (parameter)
                        {
                            case "cycle": oldVal = settings.DayNightCycle; break;
                            case "weather": oldVal = settings.WeatherIntensity; break;
                        }
                        string p = parameter;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, p, oldVal.ToString(), targetMap);
                            _environmentService.ApplySettings();
                        });
                    }
                }
            }
            catch (CommandWrongUsageException ex)
            {
                SendMessage(Context, "commands:errors:wrong_usage", ex.Message);
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"Error executing EnvironmentCommand: {ex.Message}");
                SendMessage(Context, "commands:errors:execution_failed");
            }
            finally
            {
                PerformanceMonitor.StopTracking("EnvironmentCommand");
            }
        }
    }
}
