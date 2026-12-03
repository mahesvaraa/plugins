using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Localization;
using OpenMod.API.Commands;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using UnityEngine;

namespace TreasureHunter.Commands
{
    [Command("treasurelist")]
    [CommandAlias("tlist")]
    [CommandDescription("Lists all active treasure points coordinates")]
    [CommandSyntax("[page]")]
    public class CommandTreasureList : UnturnedCommand
    {
        private readonly ITreasureManager m_TreasureManager;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandTreasureList(
            ITreasureManager treasureManager,
            IStringLocalizer stringLocalizer,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_TreasureManager = treasureManager;
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var treasures = m_TreasureManager.GetTreasures();
            var config = m_Configuration.Get<TreasureHunterConfiguration>();
            int maxHits = config?.DiggingHitsRequired ?? 5;

            if (treasures.Count == 0)
            {
                await Context.Actor.PrintMessageAsync("Точки сокровищ не найдены.");
                return;
            }

            int page = 1;
            if (Context.Parameters.Count > 0)
            {
                int.TryParse(Context.Parameters[0], out page);
            }

            int itemsPerPage = 10;
            int totalPages = (int)Math.Ceiling(treasures.Count / (double)itemsPerPage);

            if (page < 1) page = 1;
            if (page > totalPages) page = totalPages;

            await Context.Actor.PrintMessageAsync($"--- Точки сокровищ (Страница {page}/{totalPages}, Всего: {treasures.Count}) ---");

            int start = (page - 1) * itemsPerPage;
            int end = Math.Min(start + itemsPerPage, treasures.Count);

            for (int i = start; i < end; i++)
            {
                var t = treasures[i];
                var pos = t.Position;
                await Context.Actor.PrintMessageAsync($"{i + 1}. X: {pos.x:F1}, Y: {pos.y:F1}, Z: {pos.z:F1} (Ударов: {t.Hits}/{maxHits})");
            }
        }
    }
}
