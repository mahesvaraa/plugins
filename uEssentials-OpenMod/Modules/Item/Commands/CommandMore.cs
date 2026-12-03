#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using Microsoft.Extensions.Localization;
using OpenMod.Core.Permissions;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Modules.Item.Commands
{
    [Command("more")]
    [CommandDescription("Repeat the previous /i command")]
    [RegisterCommandPermission("uessentials.more")]
    public class CommandMore : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly ILastItemService m_LastItemService;

        public CommandMore(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            ILastItemService lastItemService,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_LastItemService = lastItemService;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = Context.Actor as UnturnedUser;
            if (user == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.more");

            var lastItem = m_LastItemService.GetLastItem(user.SteamId.m_SteamID.ToString());
            if (lastItem == null)
            {
                await user.PrintHintAsync(m_StringLocalizer["MORE_NO_LAST_ITEM"]);
                return;
            }

            var (itemId, amount) = lastItem.Value;

            await UniTask.SwitchToMainThread();

            var itemAsset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
            if (itemAsset == null)
            {
                await user.PrintHintAsync(m_StringLocalizer["ITEM_NOT_FOUND", itemId.ToString()]);
                return;
            }

            for (int i = 0; i < amount; i++)
            {
                user.Player.Player.inventory.forceAddItem(new SDG.Unturned.Item(itemAsset.id, EItemOrigin.ADMIN), true);
            }

            await user.PrintHintAsync(m_StringLocalizer["RECEIVED_ITEM", amount, itemAsset.itemName, itemAsset.id]);
        }
    }
}
