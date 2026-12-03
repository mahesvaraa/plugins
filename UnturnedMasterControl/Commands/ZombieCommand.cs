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
    [Command("zombie")]
    [CommandDescription("Control zombie parameters")]
    [CommandSyntax("<parameter> <value> [map]")]
    public class ZombieCommand : MasterControlCommand
    {
        private readonly IZombieService _zombieService;
        private readonly IUndoService _undoService;

        public ZombieCommand(
            IZombieService zombieService,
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
            _zombieService = zombieService;
            _undoService = undoService;
        }

        protected override string Category => "Zombie";

        protected override string GetParameterDescription(string parameter)
        {
            return parameter switch
            {
                "health" => "Multiplier for zombie maximum health",
                "damage" => "Multiplier for damage dealt by zombies",
                "speed" => "Multiplier for zombie movement speed",
                "respawn_day" => "Time in seconds for zombies to respawn during the day",
                "respawn_night" => "Time in seconds for zombies to respawn during the night",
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
                suggestions.Add("respawn_day");
                suggestions.Add("respawn_night");
            }
            return await Task.FromResult(suggestions);
        }

        protected override async UniTask ExecuteCommandAsync()
        {
            PerformanceMonitor.StartTracking("ZombieCommand");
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

                // Check if map-specific override is requested (e.g. by adding 'map' at the end)
                string targetMap = null;
                if (Context.Parameters.Count > 2 && Context.Parameters[2].ToLower() == "map")
                {
                    targetMap = SDG.Unturned.Level.info?.name;
                }

                var settings = ConfigService.GetConfig<ZombieSettings>(Category, targetMap);
                bool success = true;

                if (parameter == "*")
                {
                    await ConfigService.SaveChangeAsync(Category, "health", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "damage", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "speed", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "respawn_day", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "respawn_night", valueStr, targetMap);
                }
                else
                {
                    switch (parameter)
                    {
                        case "health":
                        case "damage":
                        case "speed":
                        case "respawn_day":
                        case "respawn_night":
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
                    _zombieService.ApplySettings();
                    await LogActionAsync(Context, parameter, valueStr);
                    SendMessage(Context, "commands:success:parameter_updated", parameter, valueStr, targetMap ?? "global");

                    // For undo, we'll need to store the previous value from the settings object we fetched
                    if (parameter == "*")
                    {
                        var oldHealth = settings.HealthMultiplier;
                        var oldDamage = settings.DamageMultiplier;
                        var oldSpeed = settings.SpeedMultiplier;
                        var oldRespawnDay = settings.RespawnDayTime;
                        var oldRespawnNight = settings.RespawnNightTime;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, "health", oldHealth.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "damage", oldDamage.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "speed", oldSpeed.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "respawn_day", oldRespawnDay.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "respawn_night", oldRespawnNight.ToString(), targetMap);
                            _zombieService.ApplySettings();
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
                            case "respawn_day": oldVal = settings.RespawnDayTime; break;
                            case "respawn_night": oldVal = settings.RespawnNightTime; break;
                        }
                        string p = parameter;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, p, oldVal.ToString(), targetMap);
                            _zombieService.ApplySettings();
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
                LoggingService.LogError($"Error executing ZombieCommand: {ex.Message}");
                SendMessage(Context, "commands:errors:execution_failed");
            }
            finally
            {
                PerformanceMonitor.StopTracking("ZombieCommand");
            }
        }
    }
}
