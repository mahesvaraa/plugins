using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using UnityEngine;
using OpenMod.UnityEngine.Extensions;

using ZonePlugin.Services;
using ZonePlugin.Models;

namespace ZonePlugin.Commands
{
    [Command("zone")]
    [CommandDescription("Spawns a visual zone effect with a specific radius")]
    [CommandSyntax("<id> <radius>")]
    public class CommandZone : UnturnedCommand
    {
        private readonly IStringLocalizer<ZonePlugin> m_StringLocalizer;
        private readonly IZoneManager m_ZoneManager;

        public CommandZone(
            IStringLocalizer<ZonePlugin> stringLocalizer,
            IZoneManager zoneManager,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_ZoneManager = zoneManager;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var unturnedPlayer = (Context.Actor as UnturnedUser)?.Player ?? (Context.Actor as UnturnedPlayer);
            if (unturnedPlayer == null)
            {
                await Context.Actor.PrintMessageAsync(m_StringLocalizer["zone:player_only"]);
                return;
            }

            if (Context.Parameters.Count < 2)
            {
                throw new CommandWrongUsageException(Context);
            }

            if (!Context.Parameters.TryGet<ushort>(0, out var effectId))
            {
                await unturnedPlayer.PrintMessageAsync(m_StringLocalizer["zone:invalid_id"]);
                return;
            }

            if (!Context.Parameters.TryGet<float>(1, out var radius))
            {
                await unturnedPlayer.PrintMessageAsync(m_StringLocalizer["zone:invalid_radius"]);
                return;
            }

            await UniTask.SwitchToMainThread();

            var asset = Assets.find(EAssetType.EFFECT, effectId) as EffectAsset;
            if (asset == null)
            {
                await UniTask.SwitchToThreadPool();
                await unturnedPlayer.PrintMessageAsync(m_StringLocalizer["zone:not_found", new { Id = effectId }]);
                return;
            }

            Vector3 position = unturnedPlayer.Transform.Position.ToUnityVector();

            // Calculate scale based on radius. 
            // Assuming the Unity mesh is 1 unit wide (standard sphere/cylinder).
            // Diameter = Radius * 2
            float diameter = radius * 2f;
            Vector3 scale = new Vector3(diameter, diameter, diameter);

            var parameters = new TriggerEffectParameters(asset)
            {
                position = position,
                scale = scale,
                shouldReplicate = true,
                reliable = true,
                relevantDistance = 512f // Increase relevant distance for large zones
            };

            EffectManager.triggerEffect(parameters);

            m_ZoneManager.AddZone(new ZoneData
            {
                Position = position,
                Radius = radius,
                EffectId = effectId,
                CreatedAt = DateTime.UtcNow
            });

            await UniTask.SwitchToThreadPool();
            await unturnedPlayer.PrintMessageAsync(m_StringLocalizer["zone:success", new { Radius = radius }]);
        }
    }
}
