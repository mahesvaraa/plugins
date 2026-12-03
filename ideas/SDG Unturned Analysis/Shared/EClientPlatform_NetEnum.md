### EClientPlatform_NetEnum

**Кратко:**  
Статический класс методов расширения для бинарной упаковки платформы клиента `EClientPlatform` в сетевой поток NetPak.

**Что хранит:**
- Методы расширения без состояния.

**Основные возможности:**
- Чтение платформы из сетевого буфера объемом 2 бита (значения 0..2):
  `public static bool ReadEnum(this NetPakReader reader, out EClientPlatform value)`
- Запись значения платформы в 2 бита:
  `public static bool WriteEnum(this NetPakWriter writer, EClientPlatform value)`

**Что можно читать и менять:**
- Статические методы: `ReadEnum`, `WriteEnum`.

**Неочевидные / полезные фичи:**
- В случае выхода за границы (> 2) безопасно сбрасывает значение в `EClientPlatform.Windows` и возвращает `false`.

**Рекомендуемые методы:**
- Использовать при сериализации информации о клиенте в сетевом пакете входа `PlayerInputPacket`.

**Ограничения:**
- Статический класс расширений.
