# 10 — UI/UX: цветовая схема, ход ИИ, адаптивная вёрстка

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`).

**Goal:** устранить «прыгающую» цветовую схему (единая палитра UI и доски), показать работу ИИ («Соперник думает…»), сделать интерфейс удобным на телефоне в портрете (доска на всю ширину, крупные кнопки).

**Architecture:** правки в `Nardy.App` (Controls/BoardPalette, Views/GameScreen, NardyApplication.axaml, ViewModels/MainViewModel — только статус), `Nardy.Core`/`Nardy.AI` не менять, новых пакетов нет. Вёрстка адаптивна через переключение раскладки в code-behind `GameScreen` по ширине (порог 640 dp; в Avalonia 11.3 `VisualStateManager`/`AdaptiveTrigger` отсутствуют).

**Spec:** `docs/superpowers/specs/10-ui-ux-design.md`

## Global Constraints

- Core/AI не трогать; новые пакеты не вводить (backend.md §9).
- Привязки скомпилированные (`x:DataType`), без CommunityToolkit (backend.md §6).
- Тесты под зелёный не править; новые — по TDD.

---

### Task 1: Единая палитра (BoardPalette + ресурсы приложения)

**Files:**
- Modify: `src/Nardy.App/Controls/BoardPalette.cs`
- Modify: `src/Nardy.App/NardyApplication.axaml`, `NardyApplication.axaml.cs`
- Add: `src/Nardy.App/Controls/ThemeBrushes.cs`
- Test: `tests/Nardy.App.Tests/ThemeTests.cs` (новый)

- [x] **Step 1:** В `BoardPalette` добавить цвета интерфейса: `WindowBackground`, `PanelBackground`, `PanelBorder`, `PrimaryText`, `MutedText`, `Accent`, `AccentText`; привести обе палитры к согласованным наборам (светлая — тёплый светлый фон, тёмная — графит). Палитра — единственный источник цветов, кисти строит `ThemeBrushes`.
- [x] **Step 2:** Палитра доски в светлой теме — песочное поле/коричневые пункты согласованы с фоном окна (`Background == WindowBackground`), в тёмной — текущая тёмная, согласована с панелью. Заодно исправлена причина «коричневого фона во всё окно»: `BoardPainter.Paint` вызывал `canvas.Clear`, который в Skia игнорирует клип; заменено на `DrawRect` в пределах области доски (регрессионный тест `Отрисовка_доски_не_заливает_область_вне_своей_области`).
- [x] **Step 3:** `NardyApplication.ApplyTheme` кладёт кисти из `ThemeBrushes.BrushColors(BoardPalette.For(dark))` в `Application.Resources`, `GameScreen` использует `DynamicResource`; переключение по `IsDarkTheme` и `RequestedThemeVariant`.
- [x] **Step 4:** Тесты `ThemeTests`: обе темы, непрозрачные цвета, контраст текст/фон ≥ 4.5, акцент на панели/окне ≥ 3.0, кисти приложения совпадают с палитрой, фон доски = фон окна, заливка не выходит за область.

### Task 2: Статус «ИИ думает» и корректность очереди

**Files:**
- Modify: `src/Nardy.App/ViewModels/MainViewModel.cs`
- Test: `tests/Nardy.App.Tests/MainViewModelTests.cs` (новые проверки)

- [x] **Step 1:** При `IsAiThinking` статус = «Соперник думает…»; после `ApplyAiPlan` — «… Ваш ход — бросьте кубики.»; `CurrentPlayerText` = «Ходят: Белые», `CanRoll` = true.
- [x] **Step 2:** В `GameScreen` добавлен `ProgressBar IsIndeterminate` с `IsVisible="{Binding IsAiThinking}"`; кнопки блокируются существующими командами. Тесты: статус во время и после хода ИИ, разблокировка броска.
- [x] **Step 3:** Регрессия «устаревший результат» и остальные тесты `MainViewModel` (34) зелёные.

### Task 3: Адаптивная вёрстка GameScreen (портрет/ландшафт) и крупные кнопки

**Files:**
- Modify: `src/Nardy.App/Views/GameScreen.axaml` (+ `.cs`)
- Test: `tests/Nardy.App.Tests/LayoutTests.cs` (новый)

- [x] **Step 1:** В `GameScreen.axaml.cs`: Wide (≥ 640 dp) — `Grid ColumnDefinitions="*,320"`, доска слева, панель справа; Portrait (< 640) — `RowDefinitions="Auto,*"`, доска сверху на всю ширину (высота = ширина / 1.5), панель под ней. (В Avalonia 11.3 нет `VisualStateManager`/`AdaptiveTrigger`, поэтому переключение раскладки в code-behind по `SizeChanged`.)
- [x] **Step 2:** «Бросить кубики» — крупная кнопка (`Height=52`, `Classes="primary"`, фон/текст акцента из палитры); остальные кнопки — 44 dp. Класс назван `primary`, а не `accent`: встроенный стиль Fluent для `.accent` перехватывал цвет (teal `#007FAC`).
- [x] **Step 3:** Статус — крупнее (`FontSize=16`, `SemiBold`), «Ходят: …» — 20 Bold; кубики/счёт видны в портрете без прокрутки; настройки партии — в `Expander «Настройки партии»`.
- [x] **Step 4:** `LayoutTests`: фон из палитры через `DynamicResource`, `ProgressBar`/`IsAiThinking`, акцентная кнопка, адаптивность раскладки в code-behind.

### Task 4: Проверка

- [x] **Step 1:** `dotnet test NardyEngine.sln -m:1` — `Nardy.Tests` 516 passed / 6 skipped, `Nardy.App.Tests` 161 passed / 0 failed.
- [x] **Step 2:** `dotnet build NardyEngine.sln --no-restore -m:1` — 0 предупреждений, 0 ошибок.
- [x] **Step 3:** `dotnet build src\Nardy.App.Android -c Release -t:Run -m:1` (AOT) — сборка успешна, установлено (Debug-сборка проверена ранее).
- [x] **Step 4:** На телефоне (Release): портрет — доска на всю ширину; бросок; ход 24→22→18, 24→21→20; «Соперник думает…»; ИИ сходил; «Ходят: Белые», «Ваш ход — бросьте кубики». Скриншоты: `artifacts/ui-01-portrait.png`, `ui-02-rolled.png`, `ui-03-thinking.png`, `ui-04-after-ai.png`. Время хода ИИ на устройстве: Debug ~38 с, Release (AOT) ~12 с (10 кю, MCTS 800, 4 шага); калибровка D-016 не менялась, индикатор теперь виден.
- [x] **Step 5:** Тёмная тема на телефоне: `artifacts/ui-05-dark.png` — доска, фон окна и панель согласованы.
- [x] **Step 6:** Desktop: `--smoke` OK, `--render` светлая/тёмная OK, окно `artifacts/ui-07-desktop.png` — зелёная акцентная кнопка, тёплый фон из палитры; ландшафт Android `artifacts/ui-06-landscape.png` — широкий режим; в logcat нет FATAL/ошибок приложения.

### Task 5: Фиксация

- [x] **Step 1:** Пункты отмечены, коммит с осмысленным сообщением, `git log --oneline -3`.

---

## Результат

- **Причина «прыгающей» схемы:** `BoardPainter.Paint` делал `canvas.Clear(colors.Background)` — `SKCanvas.Clear` игнорирует клип и заливал фоном доски (`#3B2A1E`) всё окно, поэтому светлый UI (`Fluent Light`, тёмный текст) оказывался на коричневом фоне; при смене темы фон скакал.
- **Единая палитра:** `BoardPalette` — единственный источник цветов (доска + UI); `ThemeBrushes` → `Application.Resources`; светлая: окно `#F5EFE3`, панель `#FFFFFF`, акцент `#1B5E20`; тёмная: `#15171C` / `#1E222B` / `#66BB6A`. Контрасты проверены тестами (WCAG ≥ 4.5).
- **ИИ:** статус «Соперник думает…» + анимированный `ProgressBar`, блокировка ввода, после хода — «Ваш ход — бросьте кубики.», очередь человека и активный бросок; подтверждено на устройстве (2 полных цикла человек+ИИ). AI/Core и калибровка не менялись.
- **Мобильный UX:** портрет — доска на всю ширину, панель под ней; ландшафт/десктоп — доска слева, панель 320 dp справа; кнопка броска 52 dp акцентная, остальные 44 dp; настройки в `Expander`.
- **Проверка:** тесты 516+161 зелёные, сборка 0/0, `--smoke`/`--render` OK, Release APK на телефоне, скриншоты `artifacts/ui-01..ui-07`.
