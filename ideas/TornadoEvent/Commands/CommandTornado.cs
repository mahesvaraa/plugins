using System;
using Cysharp.Threading.Tasks;
using TornadoEvent.Services;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;

namespace TornadoEvent.Commands
{
    [Command("tornado")]
    [CommandDescription("Control the Tornado Disaster event")]
    [CommandSyntax("<start [effectId]> | <spawn [effectId]> | <stop>")]
    public class CommandTornado : UnturnedCommand
    {
        private readonly ITornadoService _tornadoService;
        private readonly IStringLocalizer _stringLocalizer;

        public CommandTornado(
            ITornadoService tornadoService,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            _tornadoService = tornadoService;
            _stringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();

            if (Context.Parameters.Length == 0)
            {
                await PrintAsync(_stringLocalizer["tornado_usage"]);
                return;
            }

            string subCommand = Context.Parameters[0].ToLowerInvariant();

            ushort? overrideId = null;
            string overrideGuid = null;

            if (Context.Parameters.Length > 1)
            {
                string effectArg = Context.Parameters[1];
                if (ushort.TryParse(effectArg, out ushort parsedId))
                {
                    overrideId = parsedId;
                }
                else if (Guid.TryParse(effectArg, out _))
                {
                    overrideGuid = effectArg;
                }
            }

            if (subCommand == "start")
            {
                if (_tornadoService.IsTornadoActive)
                {
                    await PrintAsync(_stringLocalizer["tornado_already_active"]);
                    return;
                }

                _tornadoService.StartTornado(overrideId, overrideGuid);
            }
            else if (subCommand == "spawn")
            {
                if (_tornadoService.IsTornadoActive)
                {
                    await PrintAsync(_stringLocalizer["tornado_already_active"]);
                    return;
                }

                if (Context.Actor is UnturnedUser user && user.Player != null)
                {
                    _tornadoService.StartTornadoAt(user.Player.Player.transform.position, overrideId, overrideGuid);
                }
                else
                {
                    _tornadoService.StartTornado(overrideId, overrideGuid);
                }
            }
            else if (subCommand == "stop")
            {
                if (!_tornadoService.IsTornadoActive)
                {
                    await PrintAsync(_stringLocalizer["tornado_not_active"]);
                    return;
                }

                _tornadoService.StopTornado();
                await PrintAsync(_stringLocalizer["tornado_stopped"]);
            }
            else
            {
                await PrintAsync(_stringLocalizer["tornado_usage"]);
            }
        }
    }
}
