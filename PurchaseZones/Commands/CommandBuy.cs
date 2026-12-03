using System;
using Cysharp.Threading.Tasks;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using PurchaseZones.Services;
using SDG.Unturned;

namespace PurchaseZones.Commands
{
    [Command("buy")]
    [CommandDescription("Купить предмет в текущей зоне")]
    public class CommandBuy : UnturnedCommand
    {
        private readonly PurchaseZoneManager m_ZoneManager;
        private readonly IStringLocalizer<PurchaseZonesPlugin> m_StringLocalizer;

        public CommandBuy(
            PurchaseZoneManager zoneManager,
            IStringLocalizer<PurchaseZonesPlugin> stringLocalizer,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_ZoneManager = zoneManager;
            m_StringLocalizer = stringLocalizer;
        }

        protected override async UniTask OnExecuteAsync()
        {
            var user = (UnturnedUser)Context.Actor;
            await m_ZoneManager.PurchaseAsync(user);
        }
    }
}
