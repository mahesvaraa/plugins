using UEssentialsOpenMod.Extensions;
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using OpenMod.UnityEngine.Extensions;
using SDG.Unturned;
using UnityEngine;

using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Commands
{
    [Command("effect")]
    [CommandDescription("Spawns an effect at your position")]
    [CommandSyntax("<id> [text1] [text2] [text3] [text4]")]
    public class CommandEffect : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;

        public CommandEffect(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["common:player_only"]);
                return;
            }

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!Context.Parameters.TryGet<ushort>(0, out var effectId))
            {
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["effect:invalid_id"]);
                return;
            }

            await UniTask.SwitchToMainThread();
            var asset = Assets.find(EAssetType.EFFECT, effectId);
            if (asset == null)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintHintAsync(m_StringLocalizer["effect:not_found", new { Id = effectId }]);
                return;
            }

            if (Context.Parameters.Count > 1)
            {
                var args = new string[Context.Parameters.Count - 1];
                for (int i = 0; i < args.Length; i++)
                {
                    args[i] = Context.Parameters[i + 1];
                }

                var unturnedPlayerInstance = unturnedPlayer.Player;
                var transportConnection = unturnedPlayerInstance.channel.owner.transportConnection;
                var effectAsset = asset as EffectAsset;

                if (args.Length == 1)
                    EffectManager.sendUIEffect(effectId, -1, transportConnection, true, args[0]);
                else if (args.Length == 2)
                    EffectManager.sendUIEffect(effectId, -1, transportConnection, true, args[0], args[1]);
                else if (args.Length == 3)
                    EffectManager.sendUIEffect(effectId, -1, transportConnection, true, args[0], args[1], args[2]);
                else if (args.Length >= 4)
                    EffectManager.sendUIEffect(effectId, -1, transportConnection, true, args[0], args[1], args[2], args[3]);
            }
            else
            {
                EffectManager.sendEffect(effectId, 128f, unturnedPlayer.Transform.Position.ToUnityVector());
            }
            await UniTask.SwitchToThreadPool();
            
            await unturnedPlayer.PrintHintAsync(m_StringLocalizer["effect:success", new { Id = effectId }]);
        }
    }
}
