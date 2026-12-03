using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Building.Events;
using OpenMod.Unturned.Players;
using SDG.Unturned;
using UEssentialsOpenMod.Services;

namespace UEssentialsOpenMod.Events
{
    public class BaseLogListener : 
        IEventListener<UnturnedStructureDamagingEvent>,
        IEventListener<UnturnedBarricadeDamagingEvent>
    {
        private readonly IBaseLogService m_BaseLogService;

        public BaseLogListener(IBaseLogService baseLogService)
        {
            m_BaseLogService = baseLogService;
        }

        public Task HandleEventAsync(object? sender, UnturnedStructureDamagingEvent @event)
        {
            if (@event.Instigator is UnturnedPlayer player)
            {
                m_BaseLogService.AddLog(
                    player.SteamId.ToString(),
                    player.SteamPlayer.playerID.characterName,
                    $"Damaged structure {@event.Buildable.StructureDrop.asset.itemName} ({@event.DamageAmount} damage)",
                    @event.Buildable.StructureDrop.model.position);
            }
            return Task.CompletedTask;
        }

        public Task HandleEventAsync(object? sender, UnturnedBarricadeDamagingEvent @event)
        {
            if (@event.Instigator is UnturnedPlayer player)
            {
                m_BaseLogService.AddLog(
                    player.SteamId.ToString(),
                    player.SteamPlayer.playerID.characterName,
                    $"Damaged barricade {@event.Buildable.BarricadeDrop.asset.itemName} ({@event.DamageAmount} damage)",
                    @event.Buildable.BarricadeDrop.model.position);
            }
            return Task.CompletedTask;
        }
    }
}
