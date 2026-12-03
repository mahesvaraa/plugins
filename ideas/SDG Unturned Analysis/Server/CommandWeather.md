### CommandWeather

**Кратко:**  
Серверная команда управления динамической погодой и климатическими эффектами на карте (`/weather <guid|asset|none|disable|storm|blizzard>`).

**Что хранит:**
- Локализованные строки команды.

**Основные возможности:**
- Сброс запланированной погоды в ясную: аргумент `0` или `none` (`LightingManager.ResetScheduledWeather`).
- Полное отключение погодных систем на карте: `disable` (`LightingManager.DisableWeather`).
- Запуск дождя и шторма: `storm` (`WeatherAssetBase.DEFAULT_RAIN`).
- Запуск снежной бури: `blizzard` (`WeatherAssetBase.DEFAULT_SNOW`).
- Запуск кастомной погоды из мода по GUID или ссылке: `LightingManager.ForecastWeatherImmediately` или перманентно `ActivatePerpetualWeather`.

**Что можно читать и менять:**
- Конструктор `CommandWeather(Local newLocalization)`.

**Неочевидные / полезные фичи:**
- Поддерживает как мгновенный вызов шторма через плавный прогноз перехода (`ForecastWeatherImmediately`), так и бесконечную перманентную погоду (`ActivatePerpetualWeather`).
- Повторный ввод той же погоды (например `/weather storm`) плавно выключает её обратно в ясное небо.

**Рекомендуемые методы:**
- Использовать для создания атмосферных ивентов на сервере.

**Ограничения:**
- Работает на запущенном сервере.
