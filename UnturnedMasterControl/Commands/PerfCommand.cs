using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.Commands
{
    [Command("mcperf")]
    [CommandDescription("Show Master Control performance stats")]
    public class PerfCommand : OpenMod.Core.Commands.Command
    {
        private readonly IPerformanceMonitor _perfMonitor;
        private readonly ISecurityService _securityService;

        public PerfCommand(
            IPerformanceMonitor perfMonitor,
            ISecurityService securityService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _perfMonitor = perfMonitor;
            _securityService = securityService;
        }

        protected override async Task OnExecuteAsync()
        {
            if (!await _securityService.HasAccessAsync(Context.Actor, "Performance"))
            {
                await Context.Actor.PrintMessageAsync("You don't have permission to view performance stats.");
                return;
            }

            await Context.Actor.PrintMessageAsync("--- Master Control Performance ---");
            // In a real implementation, we would iterate through tracked operations
            // For now, let's show some placeholder info or just a message
            await Context.Actor.PrintMessageAsync("Average operation time: " + _perfMonitor.GetAverageTime("CommandExecution") + "ms");
        }
    }
}
