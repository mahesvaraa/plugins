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
    [Command("animal")]
    [CommandDescription("Control animal parameters")]
    [CommandSyntax("<parameter> <value> [map]")]
    public class AnimalCommand : MasterControlCommand
    {
        private readonly IAnimalService _animalService;
        private readonly IUndoService _undoService;

        public AnimalCommand(
            IAnimalService animalService,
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
            _animalService = animalService;
            _undoService = undoService;
        }

        protected override string Category => "Animal";

        protected override string GetParameterDescription(string parameter)
        {
            return parameter switch
            {
                "health" => "Multiplier for animal maximum health",
                "damage" => "Multiplier for damage dealt by animals",
                "speed" => "Multiplier for animal movement speed",
                "*" => "Update all parameters at once",
                _ => base.GetParameterDescription(parameter)
            };
        }

        public override async Task<System.Collections.Generic.IEnumerable<string>> GetSuggestionsAsync(ICommandContext context, string[] parameters)
        {
            var suggestions = new System.Collections.Generic.List<string>();
            if (parameters.Length == 1)
            {
                suggestions.Add("health");
                suggestions.Add("damage");
                suggestions.Add("speed");
                suggestions.Add("*");
            }
            return await Task.FromResult(suggestions);
        }

        protected override async UniTask ExecuteCommandAsync()
        {
            PerformanceMonitor.StartTracking("AnimalCommand");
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

                var settings = ConfigService.GetConfig<AnimalSettings>(Category, targetMap);
                bool success = false;

                if (parameter == "*")
                {
                    await ConfigService.SaveChangeAsync(Category, "health", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "damage", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "speed", valueStr, targetMap);
                    success = true;
                    parameter = "all";
                }
                else
                {
                    switch (parameter)
                    {
                        case "health":
                        case "damage":
                        case "speed":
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
                    _animalService.ApplySettings();
                    await LogActionAsync(Context, parameter, valueStr);
                    SendMessage(Context, "commands:success:parameter_updated", parameter, valueStr, targetMap ?? "global");

                    if (parameter == "all")
                    {
                        var oldHealth = settings.HealthMultiplier;
                        var oldDamage = settings.DamageMultiplier;
                        var oldSpeed = settings.SpeedMultiplier;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, "health", oldHealth.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "damage", oldDamage.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "speed", oldSpeed.ToString(), targetMap);
                            _animalService.ApplySettings();
                        });
                    }
                    else
                    {
                        float oldVal = 0;
                        switch (parameter)
                        {
                            case "health": oldVal = settings.HealthMultiplier; break;
                            case "damage": oldVal = settings.DamageMultiplier; break;
                            case "speed": oldVal = settings.SpeedMultiplier; break;
                        }
                        string p = parameter;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, p, oldVal.ToString(), targetMap);
                            _animalService.ApplySettings();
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
                LoggingService.LogError($"Error executing AnimalCommand: {ex.Message}");
                SendMessage(Context, "commands:errors:execution_failed");
            }
            finally
            {
                PerformanceMonitor.StopTracking("AnimalCommand");
            }
        }
    }
}
