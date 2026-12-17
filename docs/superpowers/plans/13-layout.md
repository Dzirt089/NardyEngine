# 13 — раскладка: портрет с доской на всю ширину, широкая панель уже

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`).

**Goal:** портрет — доска на всю ширину (2:3), панель под ней; ландшафт/Desktop — панель справа уже (300 dp), доске больше места; Android — ориентация по датчику; полировка дизайна.

**Architecture:** `Nardy.App`: `Views/GameLayout.cs` (`PanelWidth` 300, `SidePanelWidth` ≤ 0.4 ширины, новая `FitBoard`), `Views/GameScreen.axaml` (мобильная раскладка — доска сверху на всю ширину, панель под ней), `Views/GameScreen.axaml.cs` (⇔ размер доски в широком режиме по `FitBoard`); `Nardy.App.Android/MainActivity.cs` — снять закрепление ландшафта. `Nardy.Core`, `Nardy.AI`, `Nardy.AI.Onnx` не меняются, пакетов нет.

**Spec:** `docs/superpowers/specs/13-layout-spec.md`

## Global Constraints

- `backend.md` §6: вид не хранит состояние игры и не считает правила.
- `AGENTS.md` §6: UI-блёндинги только с `x:DataType`; статусы — из `MainViewModel` без новых свойств, если достаточно существующих.
- `AGENTS.md` §9: тесты под зелёное не править; меняем тест, отражающий новое требование (закрепление ландшафта снято) — с явной фиксацией в плане.
- Все кисти — `DynamicResource`, стили `action` → `primary`.
- Все сборки/тесты — `-m:1`.

---

### Task 1: Чистая геометрия раскладки

**Files:** `src/Nardy.App/Views/GameLayout.cs`; `tests/Nardy.App.Tests/LayoutTests.cs`.

- [x] **Step 1:** `PanelWidth = 300`; `SidePanelWidth(width) = Math.Min(PanelWidth, Math.Max(0, width * 0.4))`.
- [x] **Step 2:** новая `FitBoard(double availableWidth, double availableHeight) → (double Width, double Height)`: вписать прямоугольник с отношением ширины к высоте `BoardAspect = 1.5`, центрирование не здесь (в виде). Нулевые входы → `(0,0)`.
- [x] **Step 3:** тесты в `LayoutTests`: `SidePanelWidth(796)=300`, `SidePanelWidth(2280)=300`, `SidePanelWidth(500)=200`; `FitBoard(496,360)≈(496,330.67)`, `FitBoard(300,760)=(300,200)`, `FitBoard(400,200)=(300,200)`; `IsWide(360,796)=false`; `MobileBoardHeight` без изменений.
- [x] **Step 4:** `dotnet test tests/Nardy.App.Tests --no-restore -m:1 --filter LayoutTests`.

### Task 2: Вид — портрет и широкая панель

**Files:** `src/Nardy.App/Views/GameScreen.axaml`, `.cs`; `tests/Nardy.App.Tests/LayoutTests.cs`.

- [x] **Step 1:** `GameScreen.axaml`: широкая панель (`ColumnDefinitions="*,300"` через code-behind) — содержимое прежнее (статус, прогресс, кубики, бейдж «нейро», кнопки, `Expander «Подробности»`, `Expander «Настройки партии»`).
- [x] **Step 2:** мобильная раскладка: `RowDefinitions="Auto,*,Auto"` — шапка (`☰`, «Ходят: …», «нейро», уровень), `MobileBoardRow` (доска во всю ширину, высота по `MobileBoardHeight`), `MobilePanel` под ней — статус, ряд действий 48 dp (`Бросить кубики`/`Пропустить`/`Отмена`, при конце — «Новая партия»), прокручиваемые «Подробности» и «Настройки партии». Нижняя шторка и её `SheetToggleButton`/`SheetDetails` убираются.
- [x] **Step 3:** `GameScreen.axaml.cs`: в мобильной — `Board.Width = width`, `Height = MobileBoardHeight(width, высота ряда)`, `HorizontalAlignment=Stretch`; в широкой — по `SizeChanged` хоста доски `(bw, bh)` центрировать `Board` с `FitBoard(bw, bh)`; шрифт/отступы не ломать.
- [x] **Step 4:** `LayoutTests`: мобильная доска без бокового `Padding` (0), панель под доской; широкий режим использует `FitBoard`; нет `SheetToggleButton`.
- [x] **Step 5:** `dotnet test tests/Nardy.App.Tests --no-restore -m:1`; Desktop `--render artifacts/layout-desktop-1280x800.png` и `--render artifacts/layout-desktop-dark-1280x800.png --dark` + `--smoke`.

### Task 3: Android — ориентация по датчику

**Files:** `src/Nardy.App.Android/MainActivity.cs`; `tests/Nardy.App.Tests/LayoutTests.cs`.

- [x] **Step 1:** убрать `ScreenOrientation = ScreenOrientation.Landscape` из `[Activity]` и `RequestedOrientation = ScreenOrientation.Landscape` из `OnCreate`; обновить XML-док («ориентация по датчику: портрет и ландшафт»).
- [x] **Step 2:** `LayoutTests`: тест `Android_приложение_работает_в_горизонтальной_ориентации` → `Android_приложение_следует_ориентации_датчика_портрет_и_ландшафт` (Assert.DoesNotContain `ScreenOrientation.Landscape`).
- [x] **Step 3:** `dotnet test tests/Nardy.App.Tests --no-restore -m:1`.

### Task 4: Сборка APK и проверка на телефоне

**Files:** сборка `src/Nardy.App.Android -c Release -m:1`; скриншоты `artifacts/layout-*`.

- [x] **Step 1:** собрать Release APK, установить (`adb install -r ...`), проверить `assets/Models/*.onnx` + `libonnxruntime.so` (уже есть).
- [x] **Step 2:** портрет: `adb shell settings put system accelerometer_rotation 0` + `user_rotation 0` (или поворот устройства), скриншот `artifacts/layout-01-portrait-levels.png`; открыть меню, список уровней (9 кю…5 дан), выбрать «9 кю» → «Новая партия», `artifacts/layout-02-portrait-game.png` (доска на всю ширину, панель под ней).
- [x] **Step 3:** ландшафт (`user_rotation 1`): `artifacts/layout-03-landscape.png` (панель 300 dp, доска крупнее); сыграть ход, дождаться хода нейро-ИИ, `artifacts/layout-04-landscape-ai.png`; замерить время, logcat без FATAL.
- [x] **Step 4:** `settings put system accelerometer_rotation 1` вернуть автоповорот.

### Task 5: Фиксация

**Files:** `docs/superpowers/plans/13-layout.md`, `docs/superpowers/plans/12-android-onnx.md` (дописать про проверку на устройстве), `DECISIONS.md` (D-017 — ONNX/Android, D-018 — раскладка), `PROJECT.md` (мин. версия Android 24, модели ассетами), коммит.

- [x] **Step 1:** заполнить «Результат» (фактические выводы команд, скриншоты).
- [x] **Step 2:** `DECISIONS.md` D-017 (ONNX Runtime + модели ассетами в APK; порт `IShortModelLoader` в `Nardy.AI`), D-018 (раскладка: портрет — доска на всю ширину, панель под ней; широкая панель 300 dp; ориентация по датчику). `PROJECT.md` — пакеты/голова Android, minSdk 24.
- [x] **Step 3:** `dotnet test NardyEngine.sln -m:1`; `git add` и коммит `feat(android): нейро-модели ассетом, раскладка портрет/ландшафт`; `git log --oneline -3`.

## Результат

**Проверка (17.12.2026).**
- `dotnet build NardyEngine.sln --no-restore -m:1`: 0 предупреждений, 0 ошибок; `dotnet test NardyEngine.sln --no-restore -m:1`: `Nardy.Tests` — 522 пройдено / 6 пропущено, `Nardy.App.Tests` — 212 пройдено / 0.
- Desktop `--smoke`: `SMOKE: OK` (уровни коротких нард 30 кю … 5 дан); `--render artifacts/layout-desktop-1280x800.png` и `--render artifacts/layout-desktop-dark-1280x800.png --dark`: `RENDER: ... (93918 байт, 1100x660)` и `(97442 байт, 1100x660)`.
- Android Release APK `src\Nardy.App.Android\bin\Release\net8.0-android34.0\ru.nardyengine.app-Signed.apk` (77 383 733 байт) установлен на `WKUYD22914002755`.
- Портрет (`user_rotation 0`, `artifacts/layout-01-portrait-start.png`): доска `BoardView [0,252][1080,972]` = 1080×720 px (2:3) на всю ширину, шапка 48 dp, панель под ней `[0,972][1080,2280]` со статусом, бейджем «нейро», действиями 48 dp, «Подробностями» и «Настройками партии» (`artifacts/layout-02c-portrait-levels.png` — строка «Модель wildbg загружена: доступны уровни 9 кю – 5 дан.», уровень 9 кю).
- Ландшафт (`user_rotation 1`, `artifacts/layout-05-landscape.png`): доска `BoardView [132,150][1464,1038]` = 1332×888 px (3:2), панель справа `[1488..2280]` (264 dp при ширине GameScreen 724 dp), бейдж «нейро»; нейро-ИИ 9 кю походил 24/20 (4), 24/23 (1) — `artifacts/layout-07-landscape-after-ai.png`, время хода ~5 с, `logcat` без FATAL. Автоповорот возвращён (`accelerometer_rotation=1`, `user_rotation=0`).
- Отличия от плана (по факту): (1) в портрете высоты строк задаёт `GameLayout.PortraitRows` в коде (`48,board,panel`; в XAML `RowDefinitions="48,*,*"`), панель не ниже 140 dp — иначе доска в Auto-строке схлопывалась до нуля; (2) в `GamePanel.axaml` вынесены общие стили и содержимое панели; (3) кнопка «Новая партия» в панели видна всегда (в широкой раскладке её не было во время партии); (4) тест `Android_приложение_работает_в_горизонтальной_ориентации` заменён на `Android_приложение_следует_ориентации_датчика`; (5) `MainActivity` — без `ScreenOrientation`.
