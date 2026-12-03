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
    [Command("player")]
    [CommandDescription("Control player parameters")]
    [CommandSyntax("<parameter> <value>")]
    public class PlayerCommand : MasterControlCommand
    {
        private readonly IPlayerService _playerService;
        private readonly IUndoService _undoService;

        public PlayerCommand(
            IPlayerService playerService,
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
            _playerService = playerService;
            _undoService = undoService;
        }

        protected override string Category => "Player";

        protected override string GetParameterDescription(string parameter)
        {
            return parameter switch
            {
                "health" => "Multiplier for player maximum health",
                "food" => "Multiplier for player maximum food/hunger",
                "water" => "Multiplier for player maximum water/thirst",
                "stamina" => "Multiplier for player maximum stamina",
                "xp" => "Multiplier for experience gained by players",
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
                suggestions.Add("food");
                suggestions.Add("water");
                suggestions.Add("stamina");
                suggestions.Add("xp");
                suggestions.Add("*");
            }
            return await Task.FromResult(suggestions);
        }

        protected override async UniTask ExecuteCommandAsync()
        {
            PerformanceMonitor.StartTracking("PlayerCommand");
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
                    targetMap = SDG.Unturned.Level.info?.name;
                }

                var settings = ConfigService.GetConfig<PlayerSettings>(Category, targetMap);
                bool success = true;

                if (parameter == "*")
                {
                    await ConfigService.SaveChangeAsync(Category, "health", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "food", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "water", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "stamina", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "xp", valueStr, targetMap);
                }
                else
                {
                    switch (parameter)
                    {
                        case "health":
                        case "food":
                        case "water":
                        case "stamina":
                        case "xp":
                            await ConfigService.SaveChangeAsync(Category, parameter, valueStr, targetMap);
                            break;
                        default:
                            SendMessage(Context, "commands:errors:invalid_parameter", parameter);
                            success = false;
                            break;
                    }
                }

                if (success)
                {
                    _playerService.ApplySettings();
                    await LogActionAsync(Context, parameter, valueStr);
                    SendMessage(Context, "commands:success:parameter_updated", parameter, valueStr, targetMap ?? "global");

                    if (parameter == "*")
                    {
                        var oldHealth = settings.MaxHealth;
                        var oldFood = settings.MaxFood;
                        var oldWater = settings.MaxWater;
                        var oldStamina = settings.MaxStamina;
                        var oldXp = settings.ExperienceMultiplier;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, "health", oldHealth.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "food", oldFood.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "water", oldWater.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "stamina", oldStamina.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "xp", oldXp.ToString(), targetMap);
                            _playerService.ApplySettings();
                        });
                    }
                    else
                    {
                        float oldVal = 0;
                        switch (parameter)
                        {
                            case "health": oldVal = settings.MaxHealth; break;
                            case "food": oldVal = settings.MaxFood; break;
                            case "water": oldVal = settings.MaxWater; break;
                            case "stamina": oldVal = settings.MaxStamina; break;
                            case "xp": oldVal = settings.ExperienceMultiplier; break;
                        }
                        string p = parameter;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, p, oldVal.ToString(), targetMap);
                            _playerService.ApplySettings();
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
                LoggingService.LogError($"Error executing PlayerCommand: {ex.Message}");
                SendMessage(Context, "commands:errors:execution_failed");
            }
            finally
            {
                PerformanceMonitor.StopTracking("PlayerCommand");
            }
        }
    }
}
