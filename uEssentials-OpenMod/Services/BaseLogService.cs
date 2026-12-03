using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using OpenMod.API.Ioc;
using SDG.Unturned;
using UnityEngine;

namespace UEssentialsOpenMod.Services
{
    [ServiceImplementation(Lifetime = ServiceLifetime.Singleton)]
    public class BaseLogService : IBaseLogService
    {
        private readonly List<BaseLogEntry> m_Logs = new();
        private const int MaxLogs = 1000;

        public void AddLog(string playerId, string playerName, string action, Vector3 position)
        {
            lock (m_Logs)
            {
                m_Logs.Add(new BaseLogEntry
                {
                    PlayerId = playerId,
                    PlayerName = playerName,
                    Action = action,
                    Position = position,
                    Timestamp = DateTime.Now
                });

                if (m_Logs.Count > MaxLogs)
                {
                    m_Logs.RemoveAt(0);
                }
            }
        }

        public List<BaseLogEntry> GetLogsNear(Vector3 position, float radius, int hours = 24)
        {
            var cutoff = DateTime.Now.AddHours(-hours);
            lock (m_Logs)
            {
                return m_Logs.Where(l => l.Timestamp >= cutoff && Vector3.Distance(l.Position, position) <= radius)
                             .OrderByDescending(l => l.Timestamp)
                             .ToList();
            }
        }
    }

    [Service]
    public interface IBaseLogService
    {
        void AddLog(string playerId, string playerName, string action, Vector3 position);
        List<BaseLogEntry> GetLogsNear(Vector3 position, float radius, int hours = 24);
    }

    public class BaseLogEntry
    {
        public string PlayerId { get; set; } = null!;
        public string PlayerName { get; set; } = null!;
        public string Action { get; set; } = null!;
        public Vector3 Position { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
