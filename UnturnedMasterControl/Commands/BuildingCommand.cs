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
    [Command("building")]
    [CommandDescription("Control building parameters")]
    [CommandSyntax("<parameter> <value>")]
    public class BuildingCommand : MasterControlCommand
    {
        private readonly IBuildingService _buildingService;
        private readonly IUndoService _undoService;

        public BuildingCommand(
            IBuildingService buildingService,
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
            _buildingService = buildingService;
            _undoService = undoService;
        }

        protected override string Category => "Building";

        protected override string GetParameterDescription(string parameter)
        {
            return parameter switch
            {
                "structure_health" => "Multiplier for structure maximum health",
                "barricade_health" => "Multiplier for barricade maximum health",
                "*" => "Update all parameters at once",
                _ => base.GetParameterDescription(parameter)
            };
        }

        public override async Task<System.Collections.Generic.IEnumerable<string>> GetSuggestionsAsync(ICommandContext context, string[] parameters)
        {
            var suggestions = new System.Collections.Generic.List<string>();
            if (parameters.Length == 1)
            {
                suggestions.Add("structure_health");
                suggestions.Add("barricade_health");
                suggestions.Add("*");
            }
            return await Task.FromResult(suggestions);
        }

        protected override async UniTask ExecuteCommandAsync()
        {
            PerformanceMonitor.StartTracking("BuildingCommand");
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

                var settings = ConfigService.GetConfig<BuildingSettings>(Category, targetMap);
                bool success = false;

                if (parameter == "*")
                {
                    await ConfigService.SaveChangeAsync(Category, "structure_health", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "barricade_health", valueStr, targetMap);
                    success = true;
                    parameter = "all";
                }
                else
                {
                    switch (parameter)
                    {
                        case "structure_health":
                        case "barricade_health":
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
                    _buildingService.ApplySettings();
                    await LogActionAsync(Context, parameter, valueStr);
                    SendMessage(Context, "commands:success:parameter_updated", parameter, valueStr, targetMap ?? "global");

                    if (parameter == "all")
                    {
                        var oldStructure = settings.StructureHealthMultiplier;
                        var oldBarricade = settings.BarricadeHealthMultiplier;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, "structure_health", oldStructure.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "barricade_health", oldBarricade.ToString(), targetMap);
                            _buildingService.ApplySettings();
                        });
                    }
                    else
                    {
                        float oldVal = 0;
                        switch (parameter)
                        {
                            case "structure_health": oldVal = settings.StructureHealthMultiplier; break;
                            case "barricade_health": oldVal = settings.BarricadeHealthMultiplier; break;
                        }
                        string p = parameter;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, p, oldVal.ToString(), targetMap);
                            _buildingService.ApplySettings();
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
                LoggingService.LogError($"Error executing BuildingCommand: {ex.Message}");
                SendMessage(Context, "commands:errors:execution_failed");
            }
            finally
            {
                PerformanceMonitor.StopTracking("BuildingCommand");
            }
        }
    }
}
