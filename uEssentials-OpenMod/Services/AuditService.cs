using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;

namespace UEssentialsOpenMod.Services
{
    [PluginServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class AuditService : IAuditService
    {
        private readonly Dictionary<string, List<AuditEntry>> m_History = new();
        private const int MaxHistory = 100;

        public void AddEntry(string playerId, string playerName, string action)
        {
            if (!m_History.TryGetValue(playerId, out var list))
            {
                list = new List<AuditEntry>();
                m_History[playerId] = list;
            }

            list.Add(new AuditEntry
            {
                Action = action,
                Timestamp = DateTime.Now
            });

            if (list.Count > MaxHistory)
            {
                list.RemoveAt(0);
            }
        }

        public List<AuditEntry> GetHistory(string playerId)
        {
            if (m_History.TryGetValue(playerId, out var list))
            {
                return list.OrderByDescending(e => e.Timestamp).ToList();
            }
            return new List<AuditEntry>();
        }
    }

    [Service]
    public interface IAuditService
    {
        void AddEntry(string playerId, string playerName, string action);
        List<AuditEntry> GetHistory(string playerId);
    }

    public class AuditEntry
    {
        public string Action { get; set; } = null!;
        public DateTime Timestamp { get; set; }
    }
}
