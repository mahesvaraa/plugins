using System;
using Cysharp.Threading.Tasks;
using GuardedAirdrop.Services;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;

namespace GuardedAirdrop.Commands
{
    [Command("airdropevent")]
    [CommandAlias("guardairdrop")]
    [CommandDescription("Manually control Guarded Airdrop events")]
    [CommandSyntax("<start/stop>")]
    public class CommandAirdropEvent : UnturnedCommand
    {
        private readonly IGuardedAirdropService _airdropService;
        private readonly IStringLocalizer _stringLocalizer;

        public CommandAirdropEvent(
            IGuardedAirdropService airdropService,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _airdropService = airdropService;
            _stringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            // Переключаемся в главный поток Unity для вызова API Unturned
            await UniTask.SwitchToMainThread();

            if (Context.Parameters.Length < 1)
            {
                await Context.Actor.PrintMessageAsync("Использование: /airdropevent <start/stop>");
                return;
            }

            string action = Context.Parameters[0].ToLowerInvariant();
            if (action == "start")
            {
                if (_airdropService.IsEventActive)
                {
                    await Context.Actor.PrintMessageAsync(_stringLocalizer["command_already_running"]);
                    return;
                }

                bool ok = _airdropService.StartGuardedAirdropEvent();
                if (ok)
                {
                    await Context.Actor.PrintMessageAsync(_stringLocalizer["command_started"]);
                }
                else
                {
                    await Context.Actor.PrintMessageAsync(_stringLocalizer["command_no_road_found"]);
                }
            }
            else if (action == "stop")
            {
                _airdropService.StopActiveEvent();
                await Context.Actor.PrintMessageAsync(_stringLocalizer["command_force_stopped"]);
            }
            else
            {
                await Context.Actor.PrintMessageAsync("Использование: /airdropevent <start/stop>");
            }
        }
    }
}
