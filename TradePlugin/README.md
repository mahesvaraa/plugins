# Advanced Trade Plugin

Плагин для системы трейда в Unturned с последовательным обменом предметами.

## Функциональность

- **Последовательный трейд**: Игрок 1 отправляет запрос → открывает инвентарь → добавляет предметы
- **Фазы трейда**: `Player1Offering` → `Player2Accepting` 
- **Временная блокировка**: Предметы удаляются из инвентаря игрока 1 при добавлении в трейд
- **Возврат предметов**: Если трейд отменен или по таймауту, предметы возвращаются владельцу
- **Таймауты**: 3 минуты для запроса, 5 минут для трейда

## Как работает

1. Игрок 1 использует команду `/trade PlayerName` для отправки запроса
2. Игрок 1 открывает инвентарь трейда и добавляет предметы для обмена
3. Игрок 2 использует команду `/accept` для принятия запроса
4. Переход к фазе принятия - игрок 2 может забрать нужные предметы
5. Остатки возвращаются игроку 1 автоматически

## Команды

Плагин предоставляет публичные методы для интеграции с OpenMod командной системой:

- `HandleTradeCommand(SteamPlayer caller, string targetPlayerName)` - отправить запрос
- `HandleAcceptCommand(SteamPlayer caller)` - принять запрос
- `HandleDeclineCommand(SteamPlayer caller)` - отклонить запрос  
- `HandleCancelCommand(SteamPlayer caller)` - отменить трейд

## Интеграция с OpenMod

Для регистрации команд создайте файлы команд OpenMod:

```csharp
// TradeCommand.cs
[Command("trade")]
public class TradeCommand : UnturnedCommand
{
    protected override async UniTask OnExecuteAsync()
    {
        var player = (UnturnedUser)Context.Actor;
        var steamPlayer = Provider.clients.FirstOrDefault(c => c.playerID.steamID.m_SteamID == player.SteamId);
        
        if (Context.Parameters.Count < 1)
        {
            await PrintAsync("Usage: /trade <player_name>", Color.yellow);
            return;
        }
        
        var targetPlayerName = Context.Parameters[0];
        AdvancedTradePlugin.AdvancedTradePlugin.Instance.HandleTradeCommand(steamPlayer, targetPlayerName);
    }
}
```

## Установка

1. Скопируйте `TradePlugin.dll` в папку `OpenMod/Plugins`
2. Создайте команды OpenMod для интеграции
3. Перезапустите сервер

## Файлы

- `AdvancedTradePlugin.cs` - основной класс плагина
- `TradePlugin.dll` - скомпилированный плагин в `bin/Debug/netstandard2.1/`

## Требования

- OpenMod 3.8.10+
- Unturned
- .NET Standard 2.1
