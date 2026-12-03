using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using UnturnedMasterControl.Database;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.Commands
{
    [Command("undo")]
    [CommandDescription("Undo the last master control action")]
    [CommandActor(typeof(ICommandActor))]
    public class UndoCommand : MasterControlCommand
    {
        private readonly IUndoService _undoService;

        public UndoCommand(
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
            _undoService = undoService;
        }

        protected override string Category => "System";

        protected override async UniTask ExecuteCommandAsync()
        {
            _undoService.UndoLastAction(Context.Actor.Id);
            SendMessage(Context, "commands:success:undo_performed");
        }
    }
}
