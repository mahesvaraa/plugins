#nullable enable
using System;
using System.Threading.Tasks;
using OpenMod.API.Users;
using OpenMod.API.Plugins;
using OpenMod.API.Ioc;
using OpenMod.Unturned.Users;
using OpenMod.API.Prioritization;
using OpenMod.Extensions.Economy.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

namespace UEssentialsOpenMod.Economy
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton, Priority = OpenMod.API.Prioritization.Priority.Low)]
    public class XpEconomyProvider : IEconomyProvider
    {
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;

        public XpEconomyProvider(IUnturnedUserDirectory unturnedUserDirectory)
        {
            m_UnturnedUserDirectory = unturnedUserDirectory;
        }

        public string CurrencyName => "Experience";

        public string CurrencySymbol => "XP";

        public Task<decimal> GetBalanceAsync(string ownerId, string ownerType)
        {
            if (ownerType != OpenMod.Core.Users.KnownActorTypes.Player)
            {
                throw new NotSupportedException("Only players are supported for XP economy.");
            }

            var unturnedPlayer = m_UnturnedUserDirectory.GetOnlineUsers().FirstOrDefault(u => u.Id.Equals(ownerId, StringComparison.OrdinalIgnoreCase));
            if (unturnedPlayer == null)
            {
                return Task.FromException<decimal>(new Exception($"Player with ID {ownerId} not found."));
            }

            return Task.FromResult((decimal)unturnedPlayer.Player.Player.skills.experience);
        }

        public Task<decimal> UpdateBalanceAsync(string ownerId, string ownerType, decimal changeAmount, string? reason)
        {
            if (ownerType != OpenMod.Core.Users.KnownActorTypes.Player)
            {
                throw new NotSupportedException("Only players are supported for XP economy.");
            }

            var unturnedPlayer = m_UnturnedUserDirectory.GetOnlineUsers().FirstOrDefault(u => u.Id.Equals(ownerId, StringComparison.OrdinalIgnoreCase));
            if (unturnedPlayer == null)
            {
                return Task.FromException<decimal>(new Exception($"Player with ID {ownerId} not found."));
            }

            var currentXp = unturnedPlayer.Player.Player.skills.experience;
            var newXp = (uint)Math.Max(0, (long)currentXp + (long)changeAmount);
            
            unturnedPlayer.Player.Player.skills.ServerSetExperience(newXp);
            return Task.FromResult((decimal)newXp);
        }

        public Task SetBalanceAsync(string ownerId, string ownerType, decimal balance)
        {
            if (ownerType != OpenMod.Core.Users.KnownActorTypes.Player)
            {
                throw new NotSupportedException("Only players are supported for XP economy.");
            }

            var unturnedPlayer = m_UnturnedUserDirectory.GetOnlineUsers().FirstOrDefault(u => u.Id.Equals(ownerId, StringComparison.OrdinalIgnoreCase));
            if (unturnedPlayer == null)
            {
                return Task.FromException(new Exception($"Player with ID {ownerId} not found."));
            }

            unturnedPlayer.Player.Player.skills.ServerSetExperience((uint)Math.Max(0, balance));
            return Task.CompletedTask;
        }
    }
}
