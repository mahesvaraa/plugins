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
    [Command("vehicle")]
    [CommandDescription("Control vehicle parameters")]
    [CommandSyntax("<parameter> <value>")]
    public class VehicleCommand : MasterControlCommand
    {
        private readonly IUndoService _undoService;
        private readonly IVehicleService _vehicleService;

        public VehicleCommand(
            IUndoService undoService,
            IVehicleService vehicleService,
            IConfigService configService,
            IDatabaseService databaseService,
            IStringLocalizer stringLocalizer,
            ILoggingService loggingService,
            IValidationService validationService,
            ISecurityService securityService,
            IPerformanceMonitor performanceMonitor,
            IServiceProvider serviceProvider) : base(configService, databaseService, stringLocalizer, loggingService, validationService, securityService, performanceMonitor, serviceProvider)
        {
            _undoService = undoService;
            _vehicleService = vehicleService;
        }

        protected override string Category => "Vehicle";

        public override async Task<System.Collections.Generic.IEnumerable<string>> GetSuggestionsAsync(ICommandContext context, string[] parameters)
        {
            var suggestions = new System.Collections.Generic.List<string>();
            if (parameters.Length == 1)
            {
                suggestions.Add("fuel");
                suggestions.Add("speed");
                suggestions.Add("health");
                suggestions.Add("*");
            }
            return await Task.FromResult(suggestions);
        }

        protected override async UniTask ExecuteCommandAsync()
        {
            PerformanceMonitor.StartTracking("VehicleCommand");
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

                var settings = ConfigService.GetConfig<VehicleSettings>(Category, targetMap);
                bool success = false;

                if (parameter == "*")
                {
                    await ConfigService.SaveChangeAsync(Category, "fuel", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "speed", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "health", valueStr, targetMap);
                    success = true;
                    parameter = "all";
                }
                else
                {
                    switch (parameter)
                    {
                        case "fuel":
                        case "speed":
                        case "health":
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
                    _vehicleService.ApplySettings();
                    await LogActionAsync(Context, parameter, valueStr);
                    SendMessage(Context, "commands:success:parameter_updated", parameter, valueStr, targetMap ?? "global");

                    if (parameter == "all")
                    {
                        var oldFuel = settings.FuelMultiplier;
                        var oldSpeed = settings.SpeedMultiplier;
                        var oldHealth = settings.HealthMultiplier;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, "fuel", oldFuel.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "speed", oldSpeed.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "health", oldHealth.ToString(), targetMap);
                            _vehicleService.ApplySettings();
                        });
                    }
                    else
                    {
                        float oldVal = 0;
                        switch (parameter)
                        {
                            case "fuel": oldVal = settings.FuelMultiplier; break;
                            case "speed": oldVal = settings.SpeedMultiplier; break;
                            case "health": oldVal = settings.HealthMultiplier; break;
                        }
                        string p = parameter;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, p, oldVal.ToString(), targetMap);
                            _vehicleService.ApplySettings();
                        });
                    }
                }
            }
            finally
            {
                PerformanceMonitor.StopTracking("VehicleCommand");
            }
        }
    }
}
