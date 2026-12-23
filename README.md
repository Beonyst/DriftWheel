# DriftWheel для Windows 10/11 x64

[![Latest release](https://img.shields.io/github/v/release/Beonyst/DriftWheel)](https://github.com/Beonyst/DriftWheel/releases/latest)
[![Windows x64](.github/windows-x64.svg)](https://github.com/Beonyst/DriftWheel/releases/latest/download/DriftWheel-Setup-x64.exe)
[![License MITNC-1.0](https://img.shields.io/badge/License-MITNC--1.0-red.svg)](LICENSE.md)

<a id="russian"></a>

**Русский** · [English](#english)

DriftWheel сглаживает прокрутку колеса мыши. В редакторе можно настроить разгон и торможение отдельно для каждой оси, переключать профили и задавать исключения для приложений.

**[Скачать установщик Windows x64](https://github.com/Beonyst/DriftWheel/releases/latest/download/DriftWheel-Setup-x64.exe)** · [ZIP без установки](https://github.com/Beonyst/DriftWheel/releases/latest/download/DriftWheel-win-x64.zip) · [Все сборки и контрольные суммы](https://github.com/Beonyst/DriftWheel/releases/latest) · [Пример настроек](config.example.json)

## Запуск в Windows

**Установщик** уже содержит .NET 8. Запустите EXE, ознакомьтесь с [политикой конфиденциальности](installer/Privacy.txt) и выберите папку. Интернет и права администратора для установки не нужны. Установщик без цифровой подписи. SHA-256 опубликован в релизе. Для удаления выйдите из DriftWheel через значок в трее и удалите программу через параметры Windows. Настройки сохранятся.

**Автозагрузка** включена по умолчанию в установщике с версии 1.0.1. Оставьте флажок «Запускать DriftWheel при входе в Windows», чтобы после перезагрузки и входа в свою учётную запись DriftWheel запускался в трее с сохранённым профилем. Для отключения откройте «Параметры» → «Приложения» → «Автозагрузка» или повторите установку со снятым флажком. Удаление приложения убирает ярлык из автозагрузки.

**ZIP без установки** не меняет автозагрузку и требует [.NET Desktop Runtime 8 x64](https://dotnet.microsoft.com/download/dotnet/8.0). Распакуйте архив целиком и запустите **DriftWheel.exe**.

При обычном запуске окно не открывается. В области уведомлений появится синий круг с бирюзовой волной. Проверьте также скрытые значки.

- Двойной щелчок открывает настройки. Выберите устройство и ось, перетащите оранжевые точки или выберите кривую, нажмите «Пробный шаг», затем «Сохранить». Изменения вступят в силу без перезапуска. Закрытие крестиком отменяет правки. «Вернуть к заводским настройкам» после подтверждения сбрасывает все профили, привязки, исключения, горячую клавишу, язык и тему. Сброс применяется только после нажатия «Сохранить» и не меняет автозагрузку.
- Правая кнопка открывает меню. В нём доступны пауза, выбор профиля, редактор, открытие и повторное чтение JSON, выход. Сначала закройте редактор перед сменой профиля или ручной правкой файла.
- **Ctrl+Alt+P** переключает паузу. При конфликте хоткея используйте меню. **Выход** завершает поток и снимает хук. Повторный запуск открывает настройки работающего экземпляра. Для старта с редактором передайте --settings.
- Ctrl и Alt с колесом проходят без изменений для сохранения штатных команд. Shift с вертикальным колесом меняет ось, прокрутка вниз направлена вправо. Отпускание модификатора прерывает инерцию.

## Настройки и профили Windows

Во вкладке **Настройки** выберите русский или английский язык и белую или тёмную тему. Щёлкните в поле горячей клавиши и нажмите новое сочетание с Ctrl, Shift или Alt. Оно переключает паузу, оставляя приложение в трее. Если сочетание занято, сохранение отменяется и действует прежняя комбинация. «Удалить программу…» запускает штатный мастер после подтверждения. В переносной копии кнопка отключена.

1. В разделе **Профили** выберите профиль, чьи параметры прокрутки хотите скопировать. Нажмите «Из запущенных процессов…» или «Выбрать EXE-файл…». Выбор файла не запускает его.
2. При необходимости отметьте «Разрешить в играх и на весь экран». Это отключает автоматическое исключение для выбранного EXE. Явный список games_blacklist действует всегда.
3. Нажмите «Настроить прокрутку →», задайте параметры и нажмите «Сохранить». Изменения на всех вкладках сохраняются вместе. «Отмена» закрывает редактор без записи изменений.
4. Профиль выбирается по имени EXE активного окна без учёта регистра. Файлы с одинаковым именем в разных папках используют общий профиль. Повторный выбор того же EXE открывает существующий профиль. Для остальных окон применяется основной профиль. Его можно сменить в трее или кнопкой «Сделать основным» для профиля без привязки.
5. Кнопки «Вверх» и «Вниз» меняют порядок профилей. Удалять можно и встроенные профили. Если удалить основной, его место займёт следующий общий профиль. Если общих профилей не осталось, программа создаст один с заводскими параметрами.

## Сборка

Нужен .NET 8 SDK. В Windows выполните из корня проекта

```powershell
dotnet restore DriftWheel.sln
dotnet build DriftWheel.sln -c Release
dotnet test Tests -c Release
dotnet publish Windows -c Release -o dist/DriftWheel
.\dist\DriftWheel\DriftWheel.exe
```

Для проверки запуска закройте обычный экземпляр и выполните `dotnet Windows/bin/Release/net8.0-windows/DriftWheel.dll --smoke`. Приложение использует временный конфиг, отключает преобразование, устанавливает хук, регистрирует хоткей, рисует редактор в память и завершает работу примерно через 14 секунд. Код 0 означает успешный запуск, 1 — ошибку, 2 — занятый экземпляр. Для создания примера в **новом** файле вместо --smoke можно передать `--example my-example.json` (перезаписывает целевой файл).

Для сборки установщика добавьте ISCC.exe из Inno Setup 6 в PATH и выполните `./installer/build.ps1` в PowerShell из корня проекта. Результат появится в `dist/setup`.

## Архитектура и порядок реализации

C# и .NET 8 позволяют разделить общую библиотеку, Win32 через P/Invoke и Linux без отдельного рантайма для UI. WinForms предоставляет цикл сообщений, NotifyIcon поверх Shell_NotifyIcon и собственный холст GDI+. Сериализация и журналирование используют System.Text.Json и Trace. Для Windows у приложения нет сторонних зависимостей времени исполнения. xUnit нужен только тестам.

```text
DriftWheel.sln
Directory.Build.props
Core/
  Core.csproj
  ScrollEngine.cs
  ScrollDispatcher.cs
  ProfileManager.cs
  WheelPolicy.cs
  WheelOutput.cs
Windows/
  DriftWheel.csproj
  Program.cs
  Native.cs
  InputHook.cs
  Injector.cs
  GameDetector.cs
  RawSource.cs
  Tray.cs
  Editor.cs
  ProfileEditor.cs
  Hotkey.cs
  Appearance.cs
  Installation.cs
  Graph.cs
Linux/
  Linux.csproj
  Program.cs
Tests/
  Tests.csproj
  Tests.cs
config.example.json
```

1. **Перехват и вывод.** [InputHook](Windows/InputHook.cs) устанавливает WH_MOUSE_LL на выделенном потоке. Из старшего слова mouseData берётся знаковая дельта WM_MOUSEWHEEL или WM_MOUSEHWHEEL. [WheelPolicy](Core/WheelPolicy.cs) исключает события с маркером 0x4452574C или флагами инъекции. Хук возвращает 1 только после принятия импульса. [Injector](Windows/Injector.cs) отправляет малые дельты через SendInput с dwExtraInfo. Отправка выполняется в отдельном потоке ScrollDispatcher. При задержке SendInput новые дельты суммируются, а обработчик хука продолжает принимать события. Две оси имеют отдельные накопители. Для обычной мыши WheelOutput резервирует первые 8 единиц щелчка для быстрого старта в пределах лимита скорости и объединяет остальные дельты до 8 единиц или до первого такта по истечении 8 мс. В конце движения шаг уменьшается до одной единицы. Для тачпада и неполных шагов группировка отключена. Во время движения ожидание сообщений ограничено 3 мс, при простое 100 мс. Это целевой интервал, планировщик может его увеличить.
2. **Физика.** [ScrollEngine](Core/ScrollEngine.cs) строит безразмерную скорость f(t). До времени A она равна easing(t/A), затем при u = (t−A)/τ от 0 до 1 действует exp(−u). На отрезке от 1 до 4 скорость плавно снижается до нуля по формуле ((4−u)/3)³/e. В точке перехода совпадают скорость и её производная. Площадь разгона I вычисляется по 128 трапециям. Для входа d и множителя k скорость в единицах/мс равна d·k·f(t)/(I+τ·(1−1/(4e))). Движок интегрирует разность площадей между отсчётами. Импульсы складываются, избыток сверх max_speed переносится на следующие кадры. Дробная ошибка округления сохраняется. Разворот гасит старое движение. При паузе, смене окна, модификаторов, устройства или настроек хвост отменяется.
3. **Профили.** [ProfileManager](Core/ProfileManager.cs) проверяет JSON и заменяет файл через временную копию. Сначала выбираются профиль, устройство и ось, затем применяются поля apps. Выбор зависит от активного окна, даже если указатель над другим приложением.
4. **Игры.** [GameDetector](Windows/GameDetector.cs) проверяет PID активного окна, имя, чёрный список и WS_POPUP с прямоугольником, покрывающим текущий монитор. Геометрия считывается повторно, процесс поддерживает PerMonitorV2. При смене окна список модулей проверяется асинхронно. До распознавания окна события проходят напрямую. Подстрока game, UnityPlayer.dll, Vulkan и Steam Overlay считаются признаками игры. Возможны ошибки в обе стороны. Реальная цепочка обмена DirectX/Vulkan не исследуется. Используйте games_blacklist для гарантированного исключения по имени.
5. **Источник.** [RawSource](Windows/RawSource.cs) слушает Raw Input HID Digitizers/Touch Pad в скрытом окне. Принимаются во внимание сообщения за последние 65 мс и сигнатура 0xFF515700 с маской 0xFFFFFF00 в extra info. Сигнатура встречается и у других указателей. Не все драйверы выдают эту информацию, первое событие может попасть в профиль мыши. Жесты, которые не порождают доступных физических событий колеса, остаются системными.
6. **Настройки.** [Tray](Windows/Tray.cs), [Editor](Windows/Editor.cs) и [Graph](Windows/Graph.cs) используют отдельный UI-поток. Верхний график показывает разгон, нижний — скорость одиночного импульса с отсечкой по пределу, без задержки избытка. «Пробный шаг» прокручивает список месяцев или ряд карточек через тот же WheelOutput, что используется для ввода Windows. Перетаскивание включает custom_bezier. Координата x обращается двоичным поиском.

## JSON

Рабочий файл **%APPDATA%\\DriftWheel\\config.json** создаётся при первом запуске. Рядом находится drift.log. При ошибке JSON исправьте файл либо сохраните его под другим именем и перезапустите приложение для восстановления defaults. Полный пример находится в [config.example.json](config.example.json). В JSON допустима запись плюса как `\u002B`.

```json
{
  "active": "default",
  "hotkey": "Ctrl+Alt+P",
  "skip_fullscreen": true,
  "detect_games": true,
  "games_blacklist": ["arena.exe"],
  "profiles": {
    "default": {
      "scroll_enabled": true,
      "horizontal_enabled": true,
      "shift_horizontal": true,
      "mouse": {
        "accel_time": 36, "decel_tau": 200,
        "max_speed": 4800, "step_multiplier": 1,
        "easing": "custom_bezier",
        "x1": 0.5552940964698792, "y1": 0.28282827138900757,
        "x2": 0, "y2": 0.5252525210380554
      },
      "horizontal": { "decel_tau": 60 },
      "touchpad": { "accel_time": 10, "decel_tau": 26 },
      "touchpad_horizontal": { "accel_time": 12, "decel_tau": 30 },
      "apps": {
        "excel.exe": { "multiplier": 1.2, "inertia": 75, "horizontal": true },
        "editor.exe": { "scroll_enabled": false }
      }
    }
  }
}
```

| Поле | Смысл |
| --- | --- |
| active, profiles | Имя основного профиля без привязки и список профилей. Порядок отображения совпадает с порядком записи |
| language, theme | ru или en, light или dark |
| target_exe | Необязательное уникальное имя EXE для автоматического выбора профиля, например editor.exe |
| allow_in_games | Разрешить привязанному профилю работать в играх и полноэкранных окнах. По умолчанию false |
| hotkey | Один или несколько Ctrl, Alt, Shift, Win через + и имя клавиши WinForms Keys, например Ctrl+F8 |
| accel_time, decel_tau | 1–1000 и 1–2000 мс |
| max_speed | 120–60000 единиц колеса в секунду, отдельно по осям |
| step_multiplier | 0.05–10. Один обычный щелчок даёт 120 × множитель |
| easing | linear, ease_out_cubic, ease_out_quint, spring (критическое затухание), custom_bezier |
| x1, y1, x2, y2 | Координаты двух точек в пределах 0–1 |
| apps | Имена exe без учёта регистра. multiplier и inertia замещают step_multiplier и decel_tau. horizontal и scroll_enabled разрешают или запрещают обработку. Отсутствующие параметры наследуются |
| games_blacklist | Точные имена exe. Действует даже при выключенном detect_games |

В Windows единицы колеса не равны пикселям. Браузер или таблица могут накапливать значения до 120, применять собственное сглаживание или игнорировать малые дельты. При запуске целевого окна с повышенными правами UIPI может блокировать SendInput. Первый перехваченный шаг при отказе может потеряться. Затем программа на 2 секунды пропускает ввод. Для таких приложений рекомендуется исключение через apps.

## Linux 64-bit, экспериментально

Скачайте [архив для Linux](https://github.com/Beonyst/DriftWheel/releases/latest/download/DriftWheel-linux-64.zip), распакуйте и выполните `dotnet driftwheel-linux.dll /dev/input/eventN config.example.json`. Для сборки из исходников используйте проект Linux. Нужны .NET 8, libevdev.so.2, доступ на чтение к выбранной физической мыши и запись в /dev/uinput. Используйте узко заданные права для выбранного устройства. Адаптер читает evdev напрямую и использует [libevdev для эксклюзивного захвата](https://www.freedesktop.org/software/libevdev/doc/latest/group__init.html) и [создания виртуальной мыши](https://www.freedesktop.org/software/libevdev/doc/latest/group__uinput.html).

```bash
dotnet test Tests
dotnet run --project Linux -- /dev/input/eventN ./config.json
```

Замените eventN на путь **физической мыши**, проверив /dev/input/by-id/. Остановите через Ctrl+C. Адаптер временно захватывает устройство, передаёт перемещения и кнопки, генерирует REL_WHEEL_HI_RES и REL_HWHEEL_HI_RES с совместимыми обычными шагами. При закрытии дескриптора захват снимается. Поддерживаются активный профиль мыши и две оси. Трей, UI, горячие клавиши, Shift, определение приложений, игр и тачпада реализованы только для Windows. После изменений JSON перезапустите Linux-процесс.

## Приёмка

Отметки отражают выполненные проверки. Для ручных сценариев используйте обычный сеанс Windows со включённым профилем default.

- [x] Release-сборка решения и публикация Windows x64.
- [x] 29 тестов xUnit, включая детерминизм, экспоненту, все кривые, серии, реверс, дроби, правила приложений, JSON, маркер и Shift.
- [x] Windows smoke-тест с хуком, хоткеем, треем и отрисовкой формы в память.
- [x] В простое с пассивным хуком за 10 секунд около 0,16% одного логического ядра на машине разработки.
- [x] Ctrl+Alt+P переключает состояние в обе стороны. Сохранение 37 мс и повторное открытие проверены через UI, исходные 36 мс восстановлены.
- [x] Edge воспроизвёл траекторию Tests/preview.html с контрольными позициями 120, 240, 360 и 720 px. Для повторения задайте DRIFTWHEEL_PREVIEW равной абсолютному пути существующей папки при запуске тестов и скопируйте preview.html рядом с созданным trace.js. Это тест рендеринга без хука. Tests/wheel.html отдельно измеряет реальное колесо.
- [ ] Edge, Chrome и Firefox — прокрутить длинную страницу, проверить плавность, остановку и отсутствие рекурсии при реальном SendInput.
- [ ] Во время серии нажать Ctrl+Alt+P, проверить мгновенную паузу и возобновление.
- [ ] Переключиться в полноэкранную игру и обратно, проверить пассивный режим и смену профиля при Alt+Tab.
- [ ] В Excel проверить наклон колеса и Shift с вертикальным колесом.
- [ ] На ноутбуке задать заметно разные значения τ и сравнить мышь с тачпадом.
- [ ] Перенести редактор между мониторами с разным DPI. Перетащить точки, сохранить, открыть снова и проверить изменение прокрутки без перезапуска.
- [ ] Измерить нагрузку при непрерывной прокрутке.
- [ ] Проверить Linux с реальной мышью и uinput.

[Участие](CONTRIBUTING.md) · [Правила общения](CODE_OF_CONDUCT.md) · [Безопасность](SECURITY.md) · [Лицензия MITNC-1.0](LICENSE.md#russian)

---

<a id="english"></a>

[Русский](#russian) · **English**

## DriftWheel for Windows 10/11 x64

DriftWheel smooths mouse wheel scrolling. Tune acceleration and deceleration for each axis, switch profiles and override settings for individual apps.

1. [Download the Windows x64 installer](https://github.com/Beonyst/DriftWheel/releases/latest/download/DriftWheel-Setup-x64.exe). It includes .NET 8 and installs offline for your account. The installer is unsigned. Check its SHA-256 against the release. Starting with installer 1.0.1, **Start DriftWheel when I sign in to Windows** is selected by default. This adds a shortcut to your Startup folder. Clear the option during setup or disable DriftWheel under Settings → Apps → Startup. Uninstalling removes the shortcut.
2. For portable use, install the [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0), [download the Windows ZIP](https://github.com/Beonyst/DriftWheel/releases/latest/download/DriftWheel-win-x64.zip), extract the entire folder and run **DriftWheel.exe**. Look for a blue icon with a turquoise wave in the notification area.
3. Double-click the icon to edit curves and test a scroll step. The preview scrolls a list vertically or cards horizontally. Factory reset restores all profiles, exceptions and the shortcut. Save to apply changes, or close the editor to discard them. Right-click to switch profiles or exit. Press **Ctrl+Alt+P** to pause or resume.

Hold Shift to scroll horizontally. Ctrl and Alt wheel shortcuts pass through. Settings live in `%APPDATA%\DriftWheel\config.json`. See the [example](config.example.json).

## Build

On Windows with the .NET 8 SDK, run these commands from the repository root.

```powershell
dotnet build DriftWheel.sln -c Release
dotnet test Tests -c Release
dotnet publish Windows -c Release -r win-x64 --self-contained false -o dist/DriftWheel
```

### Windows settings and profiles

In **Settings**, choose Russian or English, select a light or dark theme, or focus the shortcut field and press a new combination with Ctrl, Alt or Shift. The shortcut pauses or resumes smoothing. An unavailable shortcut leaves your existing settings intact. Installed copies can launch the Windows uninstaller after confirmation.

In **Profiles**, select a source profile, then choose a running process or browse for an EXE. Open **Edit scrolling** and save. DriftWheel matches the foreground window by executable name, regardless of folder or case. Other windows use the default profile. Enable **Allow in games and full screen** for individual games if needed. Explicit blacklist entries still take priority. Use Up, Down and Delete to manage the list. Removing the last unbound profile restores a factory fallback.

## Experimental Linux console

[Download the Linux archive](https://github.com/Beonyst/DriftWheel/releases/latest/download/DriftWheel-linux-64.zip) and extract it. You need a 64-bit .NET 8 runtime, libevdev.so.2, read access to the selected physical mouse and write access to /dev/uinput. Identify the mouse under /dev/input/by-id/ before replacing eventN below. The process grabs the device exclusively until you press Ctrl+C. Windows tray controls and app detection are unavailable.

```sh
dotnet driftwheel-linux.dll /dev/input/eventN config.example.json
```

[Contributing](CONTRIBUTING.md) · [Code of conduct](CODE_OF_CONDUCT.md) · [Security](SECURITY.md) · [MITNC-1.0 license](LICENSE.md)
