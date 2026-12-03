using System;
using LiteDB;

namespace ShopSystem.Database.Models
{
    public class DbPlayer
    {
        [BsonId]
        public string Id { get; set; } = string.Empty; // SteamID
        
        public string Name { get; set; } = string.Empty;
        
        public decimal Balance { get; set; }
        
        public int Points { get; set; }
        
        public decimal Bounty { get; set; }
        
        public int Kills { get; set; }
        
        public int Deaths { get; set; }
        
        public int ZombieKills { get; set; }
        
        public int Playtime { get; set; } // in minutes
        
        public string LastIp { get; set; } = string.Empty;
        
        public DateTime LastLogin { get; set; }
        
        public DateTime FirstLogin { get; set; }
    }
}
