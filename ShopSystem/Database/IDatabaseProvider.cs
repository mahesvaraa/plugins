using System;
using LiteDB;
using OpenMod.API.Plugins;
using ShopSystem.Database.Models;

namespace ShopSystem.Database
{
    public interface IDatabaseProvider : IDisposable
    {
        ILiteCollection<DbPlayer> Players { get; }
        ILiteCollection<DbShopItem> ShopItems { get; }
        ILiteCollection<DbShopVehicle> ShopVehicles { get; }
        void Initialize(string dbPath);
        void Save();
    }

    public class LiteDbProvider : IDatabaseProvider
    {
        private LiteDatabase? m_Database;

        public ILiteCollection<DbPlayer> Players => m_Database?.GetCollection<DbPlayer>("players") ?? throw new InvalidOperationException("Database not initialized");
        public ILiteCollection<DbShopItem> ShopItems => m_Database?.GetCollection<DbShopItem>("shop_items") ?? throw new InvalidOperationException("Database not initialized");
        public ILiteCollection<DbShopVehicle> ShopVehicles => m_Database?.GetCollection<DbShopVehicle>("shop_vehicles") ?? throw new InvalidOperationException("Database not initialized");

        public void Initialize(string dbPath)
        {
            if (m_Database != null) return;

            // Создаем директорию если её нет
            var directory = System.IO.Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrEmpty(directory) && !System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }

            // Используем ConnectionString для настройки общего доступа
            var connectionString = new ConnectionString(dbPath)
            {
                Connection = ConnectionType.Shared // Позволяет другим программам (LiteDB Studio) открывать файл в режиме чтения
            };

            m_Database = new LiteDatabase(connectionString);
        }

        public void Save()
        {
            m_Database?.Checkpoint();
        }

        public void Dispose()
        {
            m_Database?.Dispose();
        }
    }
}
