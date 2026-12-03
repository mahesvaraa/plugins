using System;
using System.Drawing;
using Cysharp.Threading.Tasks;
using OpenMod.API.Commands;
using OpenMod.Core.Commands;
using OpenMod.Unturned.Commands;
using OpenMod.Unturned.Users;
using SDG.Unturned;

namespace BarricadeGun.Commands
{
    [Command("gun_barricade")]
    [CommandAlias("gb")]
    [CommandAlias("barricadegun")]
    [CommandSyntax("[id|off]")]
    [CommandDescription("Включает или выключает режим стрельбы баррикадами (пенная пушка).")]
    public class BarricadeGunCommand : UnturnedCommand
    {
        private readonly BarricadeGunPlugin m_Plugin;

        public BarricadeGunCommand(IServiceProvider serviceProvider, BarricadeGunPlugin plugin) 
            : base(serviceProvider)
        {
            m_Plugin = plugin;
        }

        protected override async UniTask OnExecuteAsync()
        {
            if (Context.Actor is not UnturnedUser user)
            {
                throw new UserFriendlyException("Эта команда может быть выполнена только игроком на сервере.");
            }

            var player = user.Player.Player;
            var steamId = user.SteamId;

            // Если передали аргумент "off", "stop" или "0" — выключаем
            if (Context.Parameters.Length > 0)
            {
                string arg = Context.Parameters[0].ToLowerInvariant();
                if (arg == "off" || arg == "stop" || arg == "disable" || arg == "0")
                {
                    if (m_Plugin.DisableForPlayer(steamId))
                    {
                        await PrintAsync("Режим стрельбы баррикадами отключен.", Color.Yellow);
                    }
                    else
                    {
                        await PrintAsync("Режим стрельбы баррикадами уже был отключен.", Color.Gray);
                    }
                    return;
                }
            }

            // Проверяем, держит ли игрок оружие в руках
            if (player.equipment.useable is not UseableGun)
            {
                await PrintAsync("Внимание: возьмите огнестрельное оружие в руки для стрельбы баррикадами!", Color.Orange);
            }

            ushort barricadeId;

            if (Context.Parameters.Length == 0)
            {
                // Если аргументов нет, и режим уже включен — выключаем (тоггл)
                if (m_Plugin.IsActive(steamId, out ushort currentId))
                {
                    m_Plugin.DisableForPlayer(steamId);
                    await PrintAsync("Режим стрельбы баррикадами отключен.", Color.Yellow);
                    return;
                }

                // Иначе берем ID по умолчанию из конфигурации
                barricadeId = m_Plugin.Config.DefaultBarricadeId;
            }
            else
            {
                // Парсим переданный ID
                if (!ushort.TryParse(Context.Parameters[0], out barricadeId))
                {
                    throw new UserFriendlyException("Неверный ID баррикады. Используйте: /gun_barricade <id> или /gun_barricade off");
                }
            }

            // Валидируем, что предмет с таким ID существует и является баррикадой
            ItemAsset itemAsset = Assets.find(EAssetType.ITEM, barricadeId) as ItemAsset;
            if (itemAsset == null)
            {
                throw new UserFriendlyException($"Предмет с ID {barricadeId} не найден в базе ассетов игры.");
            }

            if (itemAsset is not ItemBarricadeAsset barricadeAsset)
            {
                throw new UserFriendlyException($"Предмет \"{itemAsset.itemName}\" (ID: {barricadeId}) не является баррикадой!");
            }

            // Активируем режим для игрока
            m_Plugin.EnableForPlayer(steamId, barricadeId);

            string itemName = string.IsNullOrEmpty(barricadeAsset.itemName) ? barricadeId.ToString() : barricadeAsset.itemName;
            await PrintAsync($"[GLOO Cannon] Режим активирован! Ваше оружие стреляет: {itemName} (ID: {barricadeId}).", Color.Green);
            await PrintAsync("Стреляйте в стены, пол, потолок или ранее созданные баррикады. Отключение: /gun_barricade off", Color.Cyan);
        }
    }
}
