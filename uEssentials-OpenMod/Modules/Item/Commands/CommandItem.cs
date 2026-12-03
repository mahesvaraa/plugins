#nullable enable
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using SDG.Unturned;
using System;
using System.Linq;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using OpenMod.Unturned.Items;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Extensions;
using System.Collections.Generic;

using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Modules.Item.Commands
{
    [Command("item")]
    [CommandAlias("i")]
    [CommandDescription("Give an item to you/another player")]
    [RegisterCommandPermission("uessentials.item")]
    [RegisterCommandPermission("uessentials.item.other")]
    [RegisterCommandPermission("uessentials.item.all")]
    [RegisterCommandPermission("uessentials.bypass.blacklist.item")]
    public class CommandItem : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly ILastItemService m_LastItemService;
        private readonly IConfiguration m_Configuration;

        public CommandItem(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IUnturnedUserDirectory unturnedUserDirectory,
            ILastItemService lastItemService,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_LastItemService = lastItemService;
            m_Configuration = configuration;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            UnturnedUser? targetPlayer = null;
            ItemAsset? itemAsset = null;
            ushort amount = 1;
            bool giveToAll = false;

            string itemSearch = Context.Parameters[0];

            if (Context.Parameters.Count >= 2)
            {
                if (!ushort.TryParse(Context.Parameters[1], out amount))
                {
                    amount = 1;
                }
            }

            var config = m_Configuration.Get<UEssentialsConfiguration>();
            if (config != null && amount > config.ItemSpawnLimit && !await Context.Actor.HasPermissionAsync("uessentials.bypass.limit.item"))
            {
                 await Context.Actor.PrintHintAsync(m_StringLocalizer["ITEM_SPAWN_LIMIT_EXCEEDED", config.ItemSpawnLimit]);
                 return;
            }

            if (Context.Parameters.Count >= 3)
            {
                var playerName = Context.Parameters[2];
                if (playerName.Equals("all", StringComparison.OrdinalIgnoreCase))
                {
                    await CheckPermissionAsync("uessentials.item.all");
                    giveToAll = true;
                }
                else
                {
                    await CheckPermissionAsync("uessentials.item.other");
                    targetPlayer = m_UnturnedUserDirectory.FindUser(playerName, UserSearchMode.FindByName) as UnturnedUser;
                    if (targetPlayer == null)
                    {
                        await Context.Actor.PrintHintAsync(m_StringLocalizer["PLAYER_NOT_FOUND", playerName]);
                        return;
                    }
                }
            }
            else
            {
                if (Context.Actor is not UnturnedUser)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                    return;
                }
                await CheckPermissionAsync("uessentials.item");
                targetPlayer = (UnturnedUser)Context.Actor;
            }

            // Find item asset
            await UniTask.SwitchToMainThread();

            ItemAsset? itemAssetFound = null;
            if (ushort.TryParse(itemSearch, out ushort itemId))
            {
                itemAssetFound = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
            }
            else
            {
                var assets = new List<ItemAsset>();
                Assets.find(assets);
                itemAssetFound = assets.FirstOrDefault(x => x.itemName != null && x.itemName.Contains(itemSearch, StringComparison.OrdinalIgnoreCase));
            }

            if (itemAssetFound == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ITEM_NOT_FOUND", itemSearch]);
                return;
            }

            itemAsset = itemAssetFound;

            if (config != null && config.GiveItemBlacklist != null && config.GiveItemBlacklist.Contains(itemAsset.id) &&
                !await Context.Actor.HasPermissionAsync("uessentials.bypass.blacklist.item"))
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["BLACKLISTED_ITEM", itemAsset.itemName, itemAsset.id]);
                return;
            }

            if (Context.Actor is UnturnedUser actorUser)
            {
                m_LastItemService.SetLastItem(actorUser.SteamId.m_SteamID.ToString(), itemAsset.id, amount);
            }

            if (giveToAll)
            {
                var users = m_UnturnedUserDirectory.GetOnlineUsers().OfType<UnturnedUser>().ToList();
                foreach (var uUser in users)
                {
                    for (int i = 0; i < amount; i++)
                    {
                        uUser.Player.Player.inventory.forceAddItem(new SDG.Unturned.Item(itemAsset.id, EItemOrigin.ADMIN), true);
                    }
                    await uUser.PrintHintAsync(m_StringLocalizer["RECEIVED_ITEM", amount, itemAsset.itemName, itemAsset.id]);
                }
                await Context.Actor.PrintHintAsync(m_StringLocalizer["GIVEN_ITEM_ALL", amount, itemAsset.itemName, itemAsset.id]);
            }
            else if (targetPlayer != null)
            {
                for (int i = 0; i < amount; i++)
                {
                    targetPlayer.Player.Player.inventory.forceAddItem(new SDG.Unturned.Item(itemAsset.id, EItemOrigin.ADMIN), true);
                }
                
                if (targetPlayer == Context.Actor)
                {
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["RECEIVED_ITEM", amount, itemAsset.itemName, itemAsset.id]);
                }
                else
                {
                    await targetPlayer.PrintHintAsync(m_StringLocalizer["RECEIVED_ITEM", amount, itemAsset.itemName, itemAsset.id]);
                    await Context.Actor.PrintHintAsync(m_StringLocalizer["GIVEN_ITEM", amount, itemAsset.itemName, itemAsset.id, targetPlayer.DisplayName]);
                }
            }
        }
    }
}


