using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using SDG.NetTransport;
using Cysharp.Threading.Tasks;

namespace UIEffectPlugin.Commands
{
    [Command("uieffect")]
    [CommandDescription("Spawns a UI effect with custom position using spacers")]
    [CommandSyntax("<id> <text> <x> <y> [width] [height]")]
    public class CommandUIEffect : UnturnedCommand
    {
        public CommandUIEffect(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        private string Translate(string key, params object[] args)
        {
            if (Plugin.Instance?.Localizer != null)
            {
                return Plugin.Instance.Localizer[key, args];
            }
            return key; // Fallback to key name if localizer is missing
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = (UnturnedUser)Context.Actor;
            var player = user.Player;

            if (Context.Parameters.Count < 4)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!Context.Parameters.TryGet<ushort>(0, out var effectId))
            {
                throw new CommandWrongUsageException(Context);
            }

            string text = Context.Parameters[1];

            if (!Context.Parameters.TryGet<int>(2, out var x) || !Context.Parameters.TryGet<int>(3, out var y))
            {
                await player.PrintMessageAsync(Translate("uieffect:invalid_number"));
                return;
            }

            // Опциональные параметры ширины и высоты
            int width = 0;
            int height = 0;
            Context.Parameters.TryGet<int>(4, out width);
            Context.Parameters.TryGet<int>(5, out height);

            await UniTask.SwitchToMainThread();

            var asset = Assets.find(EAssetType.EFFECT, effectId) as EffectAsset;
            if (asset == null)
            {
                await UniTask.SwitchToThreadPool();
                await player.PrintMessageAsync(Translate("uieffect:not_found", new { Id = effectId }));
                return;
            }

            // Используем уникальный ключ для игрока, чтобы эффекты не перекрывались
            short effectKey = (short)(player.Player.channel.owner.playerID.steamID.m_SteamID % 30000);
            var transportConnection = player.Player.channel.owner.transportConnection;

            // 1. Отправляем сам эффект
            EffectManager.sendUIEffect(effectId, effectKey, transportConnection, true);

            // 2. Устанавливаем текст (предполагаем, что компонент называется "MyText")
            EffectManager.sendUIEffectText(effectKey, transportConnection, true, "MyText", text);

            // 3. Устанавливаем позицию через спейсеры
            UpdateSpacers(effectKey, transportConnection, "x", x);
            UpdateSpacers(effectKey, transportConnection, "y", y);

            // 4. Устанавливаем размер через спейсеры (если переданы)
            if (width > 0) UpdateSpacers(effectKey, transportConnection, "w", width);
            if (height > 0) UpdateSpacers(effectKey, transportConnection, "h", height);

            await UniTask.SwitchToThreadPool();
            
            string message = Translate("uieffect:success", new { Id = effectId, X = x, Y = y });
            if (width > 0 || height > 0)
            {
                message += $" (Size: {width}x{height})";
            }
            await player.PrintMessageAsync(message);
        }

        private void UpdateSpacers(short key, ITransportConnection conn, string prefix, int value)
        {
            // Ограничиваем значение от 0 до 2047 для 11 спейсеров
            int clampedValue = Math.Max(0, Math.Min(value, 2047));

            for (int i = 0; i < 11; i++)
            {
                int bit = 1 << i; // 1, 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024
                bool isVisible = (clampedValue & bit) != 0;
                
                // Имя объекта в Unity должно быть например "x1", "x2", "x4" и т.д.
                EffectManager.sendUIEffectVisibility(key, conn, true, $"{prefix}{bit}", isVisible);
            }
        }
    }
}
