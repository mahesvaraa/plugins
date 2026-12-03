#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.Core.Permissions;
using SDG.Unturned;
using SDG.Framework.Water;
using System;
using UnityEngine;
using Microsoft.Extensions.Configuration;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Commands
{
    [Command("wild")]
    [CommandDescription("Teleport to a random ground position.")]
    [RegisterCommandPermission("uessentials.wild")]
    public class CommandWild : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandWild(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            var config = m_Configuration.Get<UEssentialsConfiguration>();
            var wildSettings = config?.Wild ?? new UEssentialsConfiguration.WildSettings();

            await UniTask.SwitchToMainThread();

            if (wildSettings.ClearInventory)
            {
                ClearInventory(user);
                await user.PrintHintAsync(m_StringLocalizer["WILD_INVENTORY_CLEARED"]);
            }

            Vector3? randomPos = FindRandomGroundPosition(wildSettings.MaxAttempts);

            if (randomPos.HasValue)
            {
                user.Player.Player.teleportToLocation(randomPos.Value, 0);
                await user.PrintHintAsync(m_StringLocalizer["WILD_TELEPORTED"]);
            }
            else
            {
                await user.PrintHintAsync(m_StringLocalizer["WILD_FAILED_FIND_SPOT"]);
            }
        }

        private Vector3? FindRandomGroundPosition(int maxAttempts)
        {
            float halfSize = Level.size / 2f;
            float border = Level.border;
            float playableHalfSize = halfSize - border;

            for (int i = 0; i < maxAttempts; i++)
            {
                float x = UnityEngine.Random.Range(-playableHalfSize, playableHalfSize);
                float z = UnityEngine.Random.Range(-playableHalfSize, playableHalfSize);
                
                Vector3 point = new Vector3(x, 0, z);
                float height = LevelGround.getHeight(point);
                
                // Unturned height can be negative or positive. 
                // We should also check for water if needed, but the user didn't specify.
                // LevelGround.getHeight returns the terrain height at that point.
                
                point.y = height + 2f; // Offset to avoid being stuck in ground

                // Check if the point is in water
                if (WaterUtility.isPointUnderwater(point))
                {
                    continue;
                }

                return point;
            }

            return null;
        }

        private void ClearInventory(UnturnedUser user)
        {
            var player = user.Player.Player;
            
            player.equipment.dequip();

            player.clothing.askWearBackpack(0, 0, new byte[0], true);
            player.clothing.askWearVest(0, 0, new byte[0], true);
            player.clothing.askWearHat(0, 0, new byte[0], true);
            player.clothing.askWearMask(0, 0, new byte[0], true);
            player.clothing.askWearGlasses(0, 0, new byte[0], true);
            player.clothing.askWearShirt(0, 0, new byte[0], true);
            player.clothing.askWearPants(0, 0, new byte[0], true);

            for (byte page = 0; page < PlayerInventory.PAGES; page++)
            {
                if (page == PlayerInventory.AREA) continue;

                var items = player.inventory.getItemCount(page);
                for (byte i = 0; i < items; i++)
                {
                    player.inventory.removeItem(page, 0);
                }
            }
        }
    }
}
