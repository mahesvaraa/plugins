using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using UnityEngine;
using OriginalArenaZone.Components;

namespace OriginalArenaZone.Commands
{
    [Command("zone")]
    [CommandDescription("Управление визуальной зоной")]
    [CommandSyntax("<radius> | stop")]
    public class CommandZone : UnturnedCommand
    {
        public CommandZone(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();

            var zoneController = OriginalArenaZonePlugin.ZoneController;
            if (zoneController == null)
            {
                await Context.Actor.PrintMessageAsync("ZoneController не инициализирован.");
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (Context.Parameters[0].Equals("stop", StringComparison.OrdinalIgnoreCase))
            {
                zoneController.StopZone();
                await Context.Actor.PrintMessageAsync("Зона остановлена.");
                return;
            }

            if (!float.TryParse(Context.Parameters[0], out float radius))
            {
                throw new CommandWrongUsageException(Context);
            }

            UnturnedUser user = (UnturnedUser)Context.Actor;
            Vector3 position = user.Player.Player.transform.position;

            zoneController.StartZone(position, radius);
            await Context.Actor.PrintMessageAsync($"Зона запущена в вашей позиции с радиусом {radius}м.");
        }
    }
}
