#nullable enable
using System.Threading.Tasks;
using OpenMod.API.Eventing;
using OpenMod.Unturned.Players.Life.Events;
using UEssentialsOpenMod.Commands;
using Cysharp.Threading.Tasks;

namespace UEssentialsOpenMod.Listeners
{
    public class BackDeathListener : IEventListener<UnturnedPlayerDeathEvent>
    {
        public Task HandleEventAsync(object? sender, UnturnedPlayerDeathEvent @event)
        {
            CommandBack.SetPreviousPosition(@event.Player.SteamId.m_SteamID, @event.Player.Player.transform.position);
            return Task.CompletedTask;
        }
    }
}
