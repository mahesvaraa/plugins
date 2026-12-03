using System;
using System.IO;
using System.Threading.Tasks;
using LiteDB;
using OpenMod.API.Ioc;
using System.Collections.Generic;
using System.Linq;

namespace UnturnedMasterControl.Database
{
    [Service]
    public interface IDatabaseService
    {
        Task<List<PersistentChange>> GetPersistentChangesAsync();
        Task SaveChangeAsync(string category, string parameter, string value, string mapName = null);
        Task LogActionAsync(string adminId, string command);
    }

    public class PersistentChange
    {
        public int Id { get; set; }
        public string Category { get; set; }
        public string Parameter { get; set; }
        public string Value { get; set; }
        public string MapName { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class AuditLog
    {
        public int Id { get; set; }
        public string AdminId { get; set; }
        public string Command { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class DatabaseService : IDatabaseService, IDisposable
    {
        private readonly LiteDatabase _database;
        private readonly string _dbPath;

        public DatabaseService()
        {
            _dbPath = Path.Combine("Plugins", "UnturnedMasterControl", "UnturnedMasterControl.db");
            var directory = Path.GetDirectoryName(_dbPath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            
            // Используем Shared режим как в ShopSystem для возможности открытия через LiteDB Studio
            _database = new LiteDatabase($"Filename={_dbPath};Connection=Shared");
            
            var changes = _database.GetCollection<PersistentChange>("persistent_changes");
            changes.EnsureIndex(x => x.Category);
            changes.EnsureIndex(x => x.Parameter);
            
            var logs = _database.GetCollection<AuditLog>("audit_logs");
            logs.EnsureIndex(x => x.AdminId);
        }

        public Task<List<PersistentChange>> GetPersistentChangesAsync()
        {
            var collection = _database.GetCollection<PersistentChange>("persistent_changes");
            return Task.FromResult(collection.FindAll().ToList());
        }

        public Task SaveChangeAsync(string category, string parameter, string value, string mapName = null)
        {
            var collection = _database.GetCollection<PersistentChange>("persistent_changes");
            
            // Удаляем старую запись для этого параметра
            collection.DeleteMany(x => 
                x.Category.Equals(category, StringComparison.OrdinalIgnoreCase) && 
                x.Parameter.Equals(parameter, StringComparison.OrdinalIgnoreCase) && 
                (x.MapName == mapName || (string.IsNullOrEmpty(x.MapName) && string.IsNullOrEmpty(mapName)))
            );

            // Добавляем новую
            collection.Insert(new PersistentChange
            {
                Category = category,
                Parameter = parameter,
                Value = value,
                MapName = mapName,
                Timestamp = DateTime.UtcNow
            });

            return Task.CompletedTask;
        }

        public Task LogActionAsync(string adminId, string command)
        {
            var collection = _database.GetCollection<AuditLog>("audit_logs");
            collection.Insert(new AuditLog
            {
                AdminId = adminId,
                Command = command,
                Timestamp = DateTime.UtcNow
            });
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _database?.Dispose();
        }
    }
}
