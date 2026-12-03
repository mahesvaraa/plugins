#nullable enable
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Core.Permissions;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using UEssentialsOpenMod.Extensions;
using SDG.Unturned;
using UnityEngine;
using OpenMod.Unturned.Items;
using OpenMod.API.Plugins;
using UEssentialsOpenMod.Configuration;

namespace UEssentialsOpenMod.Modules.Item.Commands
{
    [Command("spawnitem")]
    [CommandDescription("Spawns an item at a given position or player's location.")]
    [RegisterCommandPermission("uessentials.spawnitem")]
    [RegisterCommandPermission("uessentials.spawnitem.coords")]
    [RegisterCommandPermission("uessentials.spawnitem.other")]
    [CommandAlias("dropitem")]
    public class CommandSpawnItem : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public CommandSpawnItem(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IConfiguration configuration,
            IUnturnedUserDirectory unturnedUserDirectory,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_Configuration = configuration;
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count < 1)
            {
                throw new CommandWrongUsageException(Context);
            }

            var rawId = Context.Parameters[0];
            var rawAmount = Context.Parameters.Count >= 2 ? Context.Parameters[1] : "1";

            if (!ushort.TryParse(rawAmount, out ushort amount))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_NUMBER", rawAmount]);
                return;
            }

            ItemAsset? itemAsset = null;
            if (ushort.TryParse(rawId, out ushort itemId))
            {
                itemAsset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
            }
            else
            {
                var assets = new List<ItemAsset>();
                Assets.find(assets);
                itemAsset = assets.FirstOrDefault(x => x.itemName != null && x.itemName.Contains(rawId, StringComparison.OrdinalIgnoreCase));
            }

            if (itemAsset == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ITEM_NOT_FOUND", rawId]);
                return;
            }

            var unturnedItemAsset = itemAsset;

            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config != null && config.GiveItemBlacklist != null && config.GiveItemBlacklist.Contains(unturnedItemAsset.id) &&
                !await Context.Actor.HasPermissionAsync("uessentials.bypass.blacklist.item"))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["BLACKLISTED_ITEM", unturnedItemAsset.itemName, unturnedItemAsset.id]);
                return;
            }

            Vector3 position;
            UnturnedUser? targetUser = null;

            if (Context.Parameters.Count == 5)
            {
                await CheckPermissionAsync("uessentials.spawnitem.coords");

                if (!float.TryParse(Context.Parameters[2], out float x) ||
                    !float.TryParse(Context.Parameters[3], out float y) ||
                    !float.TryParse(Context.Parameters[4], out float z))
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["INVALID_COORDS", Context.Parameters[2], Context.Parameters[3], Context.Parameters[4]]);
                    return;
                }
                position = new Vector3(x, y, z);
                await Context.Actor.PrintHintAsync(m_StringLocalizer["SPAWNED_ITEM_AT", amount, unturnedItemAsset.itemName, x, y, z]);
            }
            else if (Context.Parameters.Count == 3)
            {
                await CheckPermissionAsync("uessentials.spawnitem.other");
                var targetName = Context.Parameters[2];
                targetUser = m_UnturnedUserDirectory.FindUser(targetName, UserSearchMode.FindByNameOrId) as UnturnedUser;
                if (targetUser == null)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", targetName]);
                    return;
                }
                
                await UniTask.SwitchToMainThread();
                position = targetUser.Player.Player.transform.position;
            }
            else
            {
                if (Context.Actor is not UnturnedUser user)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }
                await CheckPermissionAsync("uessentials.spawnitem");
                
                await UniTask.SwitchToMainThread();
                position = user.Player.Player.transform.position;
                targetUser = user;
            }

            await UniTask.SwitchToMainThread();

            var item = new SDG.Unturned.Item(unturnedItemAsset.id, true);

            for (int i = 0; i < amount; i++)
            {
                ItemManager.dropItem(item, position, false, false, true);
            }

            if (targetUser != null && targetUser != Context.Actor && Context.Parameters.Count != 5)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["SPAWNED_ITEM_OTHER", amount, unturnedItemAsset.itemName, targetUser.DisplayName]);
                await targetUser.PrintHintAsync(m_StringLocalizer["SPAWNED_ITEM", amount, unturnedItemAsset.itemName]);
            }
            else if (Context.Parameters.Count != 5)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["SPAWNED_ITEM", amount, unturnedItemAsset.itemName]);
            }
        }
    }
}



