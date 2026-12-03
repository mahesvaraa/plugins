using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Users;
using UnturnedMasterControl.Services;

namespace UnturnedMasterControl.Commands
{
    [Command("mcui")]
    [CommandDescription("Open Master Control UI")]
    public class UICommand : OpenMod.Core.Commands.Command
    {
        private readonly IUIManager _uiManager;
        private readonly ISecurityService _securityService;

        public UICommand(
            IUIManager uiManager,
            ISecurityService securityService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _uiManager = uiManager;
            _securityService = securityService;
        }

        protected override async Task OnExecuteAsync()
        {
            if (Context.Actor is UnturnedUser unturnedUser)
            {
                if (!await _securityService.HasAccessAsync(Context.Actor, "UI"))
                {
                    await Context.Actor.PrintMessageAsync("You don't have permission to open the UI.");
                    return;
                }

                _uiManager.OpenMainUI(unturnedUser.Player.Player);
            }
            else
            {
                await Context.Actor.PrintMessageAsync("This command can only be used by players.");
            }
        }
    }
}
