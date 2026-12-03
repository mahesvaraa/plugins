using System;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Unturned.Players;
using OpenMod.API.Commands;
using Microsoft.Extensions.Localization;
using UnityEngine;
using SDG.Unturned;

namespace TreasureHunter.Commands
{
    [Command("treasuretp")]
    [CommandAlias("ttp")]
    [CommandDescription("Teleports to a treasure point by index")]
    [CommandSyntax("<index>")]
    public class CommandTreasureTp : UnturnedCommand
    {
        private readonly ITreasureManager m_TreasureManager;

        public CommandTreasureTp(
            ITreasureManager treasureManager,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_TreasureManager = treasureManager;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = Context.Actor as UnturnedUser;
            if (user == null)
            {
                await Context.Actor.PrintMessageAsync("Эта команда только для игроков.");
                return;
            }

            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!int.TryParse(Context.Parameters[0], out int index) || index < 1)
            {
                await Context.Actor.PrintMessageAsync("Неверный индекс.");
                return;
            }

            var treasures = m_TreasureManager.GetTreasures();
            if (index > treasures.Count)
            {
                await Context.Actor.PrintMessageAsync($"Индекс вне диапазона (всего {treasures.Count} точек).");
                return;
            }

            var treasure = treasures[index - 1];
            var pos = treasure.Position;

            await UniTask.SwitchToMainThread();
            user.Player.Player.teleportToLocation(pos + Vector3.up * 2f, 0f);
            
            await Context.Actor.PrintMessageAsync($"Телепортация к точке #{index} ({pos.x:F1}, {pos.y:F1}, {pos.z:F1})");
        }
    }
}
