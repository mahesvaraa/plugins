using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using UnityEngine;
using ArenaZone.Services;

namespace ArenaZone.Commands
{
    [Command("arena")]
    [CommandDescription("Управление ивентом безопасной зоны (Арена)")]
    [CommandSyntax("<start|stop|status> [начальный радиус] [финальный радиус] [время сужения]")]
    public class CommandArena : UnturnedCommand
    {
        private readonly IArenaService m_ArenaService;
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandArena(
            IArenaService arenaService,
            IConfiguration configuration,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ArenaService = arenaService;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();

            if (Context.Parameters.Count == 0)
            {
                await Context.Actor.PrintMessageAsync("Использование: /arena <start|stop|status> [радиус] [целевой радиус] [время сужения (сек)]");
                return;
            }

            string subCommand = Context.Parameters[0].ToLowerInvariant();

            switch (subCommand)
            {
                case "start":
                    await HandleStartAsync();
                    break;

                case "stop":
                    await HandleStopAsync();
                    break;

                case "status":
                    await HandleStatusAsync();
                    break;

                default:
                    await Context.Actor.PrintMessageAsync("Неизвестное подкоманда. Используйте: start, stop или status.");
                    break;
            }
        }

        private async UniTask HandleStartAsync()
        {
            if (m_ArenaService.IsActive)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["arena:already_active"]);
                return;
            }

            Vector3 center = Vector3.zero;

            if (Context.Actor is UnturnedUser user)
            {
                center = user.Player.Player.transform.position;
            }
            else
            {
                await Context.Actor.PrintMessageAsync("Из консоли необходимо находиться в игре (или указать координаты).");
                return;
            }

            float initialRadius = m_Configuration.GetValue<float>("defaults:initialRadius", 100f);
            float targetRadius = m_Configuration.GetValue<float>("defaults:targetRadius", 20f);
            float shrinkDuration = m_Configuration.GetValue<float>("defaults:shrinkDuration", 60f);
            float stayDuration = m_Configuration.GetValue<float>("defaults:stayDuration", 120f);

            // Читаем опциональные параметры из команды:
            if (Context.Parameters.Count > 1 && float.TryParse(Context.Parameters[1], out float customInitial))
            {
                initialRadius = customInitial;
            }

            if (Context.Parameters.Count > 2 && float.TryParse(Context.Parameters[2], out float customTarget))
            {
                targetRadius = customTarget;
            }

            if (Context.Parameters.Count > 3 && float.TryParse(Context.Parameters[3], out float customShrink))
            {
                shrinkDuration = customShrink;
            }

            m_ArenaService.StartArena(center, initialRadius, targetRadius, shrinkDuration, stayDuration);
            await Context.Actor.PrintMessageAsync($"[Арена] Ивент успешно запущен! Радиус: {initialRadius}м -> {targetRadius}м за {shrinkDuration}с.");
        }

        private async UniTask HandleStopAsync()
        {
            if (!m_ArenaService.IsActive)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["arena:not_active"]);
                return;
            }

            m_ArenaService.StopArena();
            await Context.Actor.PrintMessageAsync("[Арена] Ивент остановлен.");
        }

        private async UniTask HandleStatusAsync()
        {
            if (!m_ArenaService.IsActive)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["arena:status_idle"]);
                return;
            }

            string msg = m_StringLocalizer["arena:status_active", new
            {
                X = m_ArenaService.Center.x.ToString("F1"),
                Z = m_ArenaService.Center.z.ToString("F1"),
                Radius = m_ArenaService.CurrentRadius,
                TargetRadius = m_ArenaService.TargetRadius.ToString("F1"),
                Phase = m_ArenaService.Phase.ToString()
            }];

            await Context.Actor.PrintMessageAsync(msg);
        }
    }
}
