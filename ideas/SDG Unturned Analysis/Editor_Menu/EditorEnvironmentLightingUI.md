### EditorEnvironmentLightingUI

**Кратко:**  
Пользовательский интерфейс редактора освещения, атмосферных параметров и погоды на карте.

**Что хранит:**
- Sleek UI контейнер: `container: SleekFullscreenBox`.
- Слайдеры небесных светил: `azimuthSlider`, `biasSlider`, `fadeSlider`, `moonSlider`, `timeSlider`.
- Слайдеры уровня моря и снега: `seaLevelSlider`, `snowLevelSlider`.
- Настройки погоды и осадков: `rainFreqField`, `rainDurField`, `snowFreqField`, `snowDurField`, `rainToggle`, `snowToggle`, `weatherGuidField`.
- Выбор времени суток: `timeButtons: ISleekButton[]`, `selectedTime: ELightingTime`.
- Цветовые палитры: `colorPickers: SleekColorPicker[]`.

**Основные возможности:**
- Настройка палитры освещения для 4 фаз суток: рассвет, день, закат, ночь.
- Конфигурация цвета солнца, неба, экватора, земли, тумана и теней.
- Управление частотой и продолжительностью дождя и снегопада.
- Предпросмотр кастомных погодных ассетов в реальном времени (`previewWeatherButton`).

**Что можно читать и менять:**
- Статические методы: `open()`, `close()`.
- Статическое свойство: `active: bool`.

**Неочевидные / полезные фичи:**
- Позволяет картоделу точно сбалансировать видимость в ночное время суток и настроить атмосферную густоту тумана.

**Рекомендуемые методы:**
- Открывать через меню `EditorEnvironmentUI.onClickedLightingButton`.

**Ограничения:**
- Клиентский UI редактора карт.
