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
    [Command("item")]
    [CommandDescription("Control item parameters")]
    [CommandSyntax("<parameter> <value>")]
    public class ItemCommand : MasterControlCommand
    {
        private readonly IItemService _itemService;
        private readonly IUndoService _undoService;

        public ItemCommand(
            IItemService itemService,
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
            _itemService = itemService;
            _undoService = undoService;
        }

        protected override string Category => "Item";

        protected override string GetParameterDescription(string parameter)
        {
            return parameter switch
            {
                "damage" => "Multiplier for item/weapon damage",
                "range" => "Multiplier for item/weapon range",
                "*" => "Update all parameters at once",
                _ => base.GetParameterDescription(parameter)
            };
        }

        public override async Task<System.Collections.Generic.IEnumerable<string>> GetSuggestionsAsync(ICommandContext context, string[] parameters)
        {
            var suggestions = new System.Collections.Generic.List<string>();
            if (parameters.Length == 1)
            {
                suggestions.Add("damage");
                suggestions.Add("range");
                suggestions.Add("*");
            }
            return await Task.FromResult(suggestions);
        }

        protected override async UniTask ExecuteCommandAsync()
        {
            PerformanceMonitor.StartTracking("ItemCommand");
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

                var settings = ConfigService.GetConfig<ItemSettings>(Category, targetMap);
                bool success = false;

                if (parameter == "*")
                {
                    await ConfigService.SaveChangeAsync(Category, "damage", valueStr, targetMap);
                    await ConfigService.SaveChangeAsync(Category, "range", valueStr, targetMap);
                    success = true;
                    parameter = "all";
                }
                else
                {
                    switch (parameter)
                    {
                        case "damage":
                        case "range":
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
                    _itemService.ApplySettings();
                    await LogActionAsync(Context, parameter, valueStr);
                    SendMessage(Context, "commands:success:parameter_updated", parameter, valueStr, targetMap ?? "global");

                    if (parameter == "all")
                    {
                        var oldDamage = settings.DamageMultiplier;
                        var oldRange = settings.RangeMultiplier;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, "damage", oldDamage.ToString(), targetMap);
                            await ConfigService.SaveChangeAsync(Category, "range", oldRange.ToString(), targetMap);
                            _itemService.ApplySettings();
                        });
                    }
                    else
                    {
                        float oldVal = 0;
                        switch (parameter)
                        {
                            case "damage": oldVal = settings.DamageMultiplier; break;
                            case "range": oldVal = settings.RangeMultiplier; break;
                        }
                        string p = parameter;
                        _undoService.RegisterAction(Context.Actor.Id, async () =>
                        {
                            await ConfigService.SaveChangeAsync(Category, p, oldVal.ToString(), targetMap);
                            _itemService.ApplySettings();
                        });
                    }
                }
            }
            finally
            {
                PerformanceMonitor.StopTracking("ItemCommand");
            }
        }
    }
}
