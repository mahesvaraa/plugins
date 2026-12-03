#nullable enable
using UEssentialsOpenMod.Extensions;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Item.Commands
{
    [Command("setattachment")]
    [CommandAlias("sments")]
    [CommandDescription("Add attachment to a weapon")]
    [CommandSyntax("<attachment name/id>")]
    [RegisterCommandPermission("uessentials.setattachment")]
    public class CommandAttachment : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private static readonly EItemType[] Types = { EItemType.BARREL, EItemType.GRIP, EItemType.MAGAZINE, EItemType.SIGHT, EItemType.TACTICAL };

        public CommandAttachment(
            IStringLocalizer<UEssentialsOpenModPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["CONSOLE_CANNOT_EXECUTE"]);
                return;
            }

            await CheckPermissionAsync("uessentials.setattachment");

            if (Context.Parameters.Count == 0)
            {
                throw new CommandWrongUsageException(Context);
            }

            ItemAsset? itemAsset = null;
            var input = Context.Parameters[0];

            await UniTask.SwitchToMainThread();

            if (ushort.TryParse(input, out ushort itemId))
            {
                if (Assets.find(EAssetType.ITEM, itemId) is ItemAsset asset && Types.Contains(asset.type))
                {
                    itemAsset = asset;
                }
            }

            if (itemAsset == null)
            {
                var assets = new List<ItemAsset>();
                Assets.find(assets);
                itemAsset = assets.FirstOrDefault(x => Types.Contains(x.type) && x.itemName != null && x.itemName.Contains(input, StringComparison.OrdinalIgnoreCase));
            }

            if (itemAsset == null)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ATTACHMENT_NOT_FOUND", input]);
                return;
            }

            var player = user.Player.Player;
            if (player.equipment.state == null || player.equipment.state.Length < 12 || player.equipment.asset == null || player.equipment.asset.type != EItemType.GUN)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ATTACHMENT_FAIL"]);
                return;
            }

            byte pos = 255;
            switch (itemAsset.type)
            {
                case EItemType.SIGHT:
                    pos = 0;
                    break;
                case EItemType.TACTICAL:
                    pos = 2;
                    break;
                case EItemType.GRIP:
                    pos = 4;
                    break;
                case EItemType.BARREL:
                    pos = 6;
                    break;
                case EItemType.MAGAZINE:
                    pos = 8;
                    break;
            }

            if (pos == 255)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["ATTACHMENT_FAIL"]);
                return;
            }

            byte[] idBytes = BitConverter.GetBytes(itemAsset.id);
            Array.Copy(idBytes, 0, player.equipment.state, pos, 2);
            player.equipment.sendUpdateState();

            await Context.Actor.PrintHintAsync(m_StringLocalizer["ATTACHMENT_SUCCESS", itemAsset.itemName, itemAsset.id]);
        }
    }
}



