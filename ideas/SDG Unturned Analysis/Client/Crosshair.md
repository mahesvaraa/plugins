### Crosshair

**Кратко:**  
Клиентский динамический прицел оружия на экране игрока. Управляет центральной точкой, четырьмя направляющими рисками и динамическим разлетом прицела при стрельбе, движении и смене положения тела.

**Что хранит:**
- UI-изображения Sleek UI: `centerDotImage`, `crosshairLeftImage`, `crosshairRightImage`, `crosshairUpImage`, `crosshairDownImage`.
- Флаги видимости элементов: `gameWantsCenterDotVisible`, `pluginAllowsCenterDotVisible`, `isGunCrosshairVisible`.
- Сглаженный угол разброса: `interpolatedSpread: float`.

**Основные возможности:**
- Динамический расчет угла разброса пули в радианах (`useableGun.CalculateSpreadAngleRadians`) и проекция на плоскость экрана камеры с учетом текущего FOV и соотношения сторон.
- Сглаживание рывков прицела через интерполяцию (`Mathf.Lerp(..., Time.deltaTime * 16f)`).
- Учет отдачи камеры от первого лица (`recoilViewmodelCameraRotation`).
- Поддержка статического прицела фиксированного размера (`OptionsSettings.useStaticCrosshair`).
- Переключение стилей прицела (Classic с квадратными рисками или современный).
- Настройка пользовательского цвета прицела (`SynchronizeCustomColors`).

**Что можно читать и менять:**
- Методы видимости: `SetGameWantsCenterDotVisible`, `SetPluginAllowsCenterDotVisible`, `SetDirectionalArrowsVisible`.
- Методы синхронизации: `SynchronizeCustomColors`, `SynchronizeImages`.

**Неочевидные / полезные фичи:**
- Разделяет разрешения видимости центральной точки на игровое (`gameWantsCenterDotVisible`) и серверно-плагиновое (`pluginAllowsCenterDotVisible`), позволяя серверным модам принудительно отключать точку для хардкорных серверов.

**Рекомендуемые методы:**
- Использовать для кастомизации HUD и управления отображением прицела.

**Ограничения:**
- Клиентский графический компонент интерфейса.
