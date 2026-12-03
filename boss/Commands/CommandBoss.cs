using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using MegaBoss.Services;

namespace MegaBoss.Commands
{
    [Command("boss")]
    [CommandDescription("Управление ивентом Мега-Босса")]
    [CommandSyntax("<make|stop|status> [игрок]")]
    public class CommandBoss : UnturnedCommand
    {
        private readonly IBossService m_BossService;
        private readonly IStringLocalizer m_StringLocalizer;

        public CommandBoss(
            IBossService bossService,
            IStringLocalizer stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_BossService = bossService;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            await UniTask.SwitchToMainThread();

            if (Context.Parameters.Count == 0)
            {
                await Context.Actor.PrintMessageAsync("Использование: /boss <make|stop|status> [игрок]");
                return;
            }

            string subCommand = Context.Parameters[0].ToLowerInvariant();

            switch (subCommand)
            {
                case "make":
                    await HandleMakeAsync();
                    break;

                case "stop":
                    await HandleStopAsync();
                    break;

                case "status":
                    await HandleStatusAsync();
                    break;

                default:
                    await Context.Actor.PrintMessageAsync("Неизвестная подкоманда. Доступно: make, stop, status");
                    break;
            }
        }

        private async UniTask HandleMakeAsync()
        {
            if (m_BossService.IsActive)
            {
                await Context.Actor.PrintMessageAsync("Мега-Босс уже активен! Сначала остановите текущего через /boss stop.");
                return;
            }

            Player? targetPlayer = null;

            if (Context.Parameters.Count > 1)
            {
                string targetName = Context.Parameters[1];
                SteamPlayer? steamPlayer = PlayerTool.getSteamPlayer(targetName);
                if (steamPlayer != null)
                {
                    targetPlayer = steamPlayer.player;
                }
            }
            else if (Context.Actor is UnturnedUser user)
            {
                targetPlayer = user.Player.Player;
            }

            if (targetPlayer == null)
            {
                await Context.Actor.PrintMessageAsync("Игрок не найден. Укажите ник игрока.");
                return;
            }

            bool success = m_BossService.MakeBoss(targetPlayer);
            if (success)
            {
                await Context.Actor.PrintMessageAsync($"Игрок {targetPlayer.channel.owner.playerID.characterName} успешно стал Мега-Боссом!");
            }
        }

        private async UniTask HandleStopAsync()
        {
            if (!m_BossService.IsActive)
            {
                await Context.Actor.PrintMessageAsync("В данный момент Мега-Босс не активен.");
                return;
            }

            m_BossService.StopBoss();
            await Context.Actor.PrintMessageAsync("Ивент Мега-Босса был остановлен.");
        }

        private async UniTask HandleStatusAsync()
        {
            if (!m_BossService.IsActive || m_BossService.BossPlayer == null)
            {
                await Context.Actor.PrintMessageAsync("В данный момент Мега-Босс не активен.");
                return;
            }

            string name = m_BossService.BossPlayer.channel.owner.playerID.characterName;
            await Context.Actor.PrintMessageAsync($"Мега-Босс: {name} | Здоровье: {m_BossService.CurrentHealth:0}/{m_BossService.MaxHealth:0} HP");
        }
    }
}
