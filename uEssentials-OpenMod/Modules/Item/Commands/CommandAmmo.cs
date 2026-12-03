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
using Microsoft.Extensions.Configuration;
using UEssentialsOpenMod.Configuration;
using OpenMod.Core.Permissions;

namespace UEssentialsOpenMod.Modules.Item.Commands
{
    [Command("ammo")]
    [CommandDescription("Get equipped weapon ammo.")]
    [RegisterCommandPermission("uessentials.ammo")]
    public class CommandAmmo : UnturnedCommand
    {
        private readonly IStringLocalizer<UEssentialsOpenModPlugin> m_StringLocalizer;
        private readonly IConfiguration m_Configuration;

        public CommandAmmo(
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

            await CheckPermissionAsync("uessentials.ammo");

            ushort amount = 1;
            if (Context.Parameters.Count > 0)
            {
                if (!ushort.TryParse(Context.Parameters[0], out amount))
                {
                    throw new CommandWrongUsageException(Context);
                }
            }

            var config = m_Configuration.Get<UEssentialsConfiguration>();
            int limit = config?.AmmoCommandSpawnLimit ?? 10;
            if (amount > limit)
            {
                amount = (ushort)limit;
            }

            await UniTask.SwitchToMainThread();

            var player = user.Player.Player;
            var equipment = player.equipment;

            if (equipment.asset is not ItemGunAsset gunAsset)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["AMMO_NOT_GUN"]);
                return;
            }

            if (Assets.find(EAssetType.ITEM, gunAsset.getMagazineID()) is not ItemMagazineAsset magAsset)
            {
                await Context.Actor.PrintHintAsync(m_StringLocalizer["AMMO_FAILED"]);
                return;
            }

            for (int i = 0; i < amount; i++)
            {
                var item = new SDG.Unturned.Item(magAsset.id, true);
                player.inventory.forceAddItem(item, true);
            }

            await Context.Actor.PrintHintAsync(m_StringLocalizer["AMMO_SUCCESS", amount, magAsset.itemName, magAsset.id]);
        }
    }
}



