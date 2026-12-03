using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;
using OpenMod.API.Ioc;

namespace ShopSystem.Services
{
    [ServiceImplementation]
    public class RankService : IRankService
    {
        private readonly IConfiguration m_Configuration;
        private List<RankInfo> m_Ranks;

        public RankService(IConfiguration configuration)
        {
            m_Configuration = configuration;
            m_Ranks = new List<RankInfo>();
            LoadRanks();
        }

        private void LoadRanks()
        {
            var rankSection = m_Configuration.GetSection("Ranks:Ranks");
            m_Ranks = rankSection.Get<List<RankInfo>>() ?? new List<RankInfo>();
            m_Ranks = m_Ranks.OrderBy(r => r.MinPoints).ToList();
        }

        public string GetRankName(int points)
        {
            if (!m_Ranks.Any()) return "None";
            
            var rank = m_Ranks.LastOrDefault(r => points >= r.MinPoints);
            return rank?.Name ?? m_Ranks.First().Name;
        }

        public int GetPointsToNextRank(int points)
        {
            var nextRank = m_Ranks.FirstOrDefault(r => r.MinPoints > points);
            if (nextRank == null) return 0;
            return nextRank.MinPoints - points;
        }

        public string? GetNextRankName(int points)
        {
            var nextRank = m_Ranks.FirstOrDefault(r => r.MinPoints > points);
            return nextRank?.Name;
        }
    }

    public class RankInfo
    {
        public string Name { get; set; } = string.Empty;
        public int MinPoints { get; set; }
    }
}
