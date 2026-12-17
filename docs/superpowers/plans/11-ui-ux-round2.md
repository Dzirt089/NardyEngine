# 11 — UI/UX раунд 2: анимации, статистика, раскладка по Go-Engine, ландшафт

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`).

**Goal:** анимировать бросок кубиков и ход шашек (особенно ИИ), показать реальную статистику партии, перестроить экран телефона по образцу Go-Engine, закрепить горизонтальную (ландшафтную) ориентацию Android, ответить на вопросы о моделях ИИ и силе соперника.

**Architecture:** `Nardy.App`: новые `Controls/BoardMotion.cs`, `Services/GameStatistics.cs`, `Views/GameLayout.cs`; правки `Controls/BoardView.cs`, `Controls/BoardPainter.cs`, `ViewModels/MainViewModel.cs`, `Views/GameScreen.axaml(.cs)`; Android-голова `MainActivity.cs` — `ScreenOrientation.Landscape`. `Nardy.Core`, `Nardy.AI` не меняются, новых пакетов нет.

**Spec:** `docs/superpowers/specs/11-ui-ux-round2-spec.md`

## Global Constraints
- Core/AI не трогать; новые пакеты не вводить (backend.md §9).
- Привязки скомпилированные (`x:DataType`), без CommunityToolkit (backend.md §6).
- Время — без `DateTime.Now`/`Stopwatch`; анимация на фиксированном шаге `DispatcherTimer` (16 мс) в виде, логика — чистые функции с `elapsedMs`.
- Тесты под зелёный не править; новые — по TDD.

---

### Task 1: Анимация броска кубиков и полёта шашек
**Files:** `src/Nardy.App/Controls/BoardMotion.cs` (new), `BoardPainter.cs`, `BoardView.cs`; `tests/Nardy.App.Tests/AnimationTests.cs` (new).
- [x] **Step 1:** Тесты `AnimationTests` (10): полёты из разницы снимков (24→22; выбивание на бар; ввод с бара; выброс в дом; несколько шагов ИИ), `FrameDice` — меняющиеся грани 1..6 до `DurationMs` и `null` после, рендер летящей шашки в середине пути.
- [x] **Step 2:** Реализованы `BoardMotion` (`BuildSteps`, шаг 240 мс), `DiceRollAnimation` (650 мс), `CheckerFlight`/`FlightStep`; `BoardPainter.Paint(..., flight)` рисует шашку между пунктами.
- [x] **Step 3:** `BoardView`: `DispatcherTimer` 16 мс, пересборка перехода от последнего показанного состояния при смене `Snapshot`, анимация кубиков при смене их значений (без реакции на смену `Used`), остановка таймера в простое.
- [x] **Step 4:** `AnimationTests` зелёные; `BoardRenderTests`/`ThemeTests` не сломаны.

### Task 2: Статистика партии
**Files:** `src/Nardy.App/Services/GameStatistics.cs` (new), `ViewModels/MainViewModel.cs`; `tests/Nardy.App.Tests/StatisticsTests.cs` (new), `MainViewModelTests.cs`.
- [x] **Step 1:** Тесты `StatisticsTests` (7): старт коротких — пипсы 167/167, в домашней зоне 5/5; старт длинных — 360/360 и 0/0; бар = 25; направление пути; домашняя зона длинных (13..18 у Чёрных).
- [x] **Step 2:** Тесты `MainViewModel`:старт — пипсы 167 и «в домашней зоне» 5; счётчик ходов растёт и откатывается `Undo`; взятие увеличивает «Сбито» и «На баре»; `OpponentInfoText` содержит уровень/вариант/цвет; `IsPlaying`.
- [x] **Step 3:** Реализованы `GameStatistics` и свойства `MainViewModel` (`StatsPipText`, `StatsHouseText`, `StatsHomeText`, `StatsBarText`, `StatsHitsText`, `StatsMovesText`, `OpponentInfoText`, `OpponentLevelText`, `IsPlaying`); учёт шагов/взятий в `PlayMove`/`ApplyAiPlan`, откат в `Undo` (расширен `TurnStart`), сброс в `PrepareGame`/`LoadPosition`; тестовый `LoadPosition(..., Dice)`.

### Task 3: Раскладка и вид GameScreen по образцу Go-Engine
**Files:** `src/Nardy.App/Views/GameLayout.cs` (new), `Views/GameScreen.axaml`, `Views/GameScreen.axaml.cs`; `tests/Nardy.App.Tests/LayoutTests.cs`.
- [x] **Step 1:** Тесты `GameLayout`: `IsWide(1180,720)`/`IsWide(796,360)` истинны, `IsWide(360,796)` ложь; `MobileBoardHeight(360,600)=240`, при малой высоте ограничена доступной.
- [x] **Step 2:** `GameScreen.axaml`: `DesktopLayout` (`*,360`, панель: статус, `ProgressBar`, кубики, кнопки 48 dp, `Expander «Подробности»` со статистикой, `Expander «Настройки партии»`); `MobileLayout` (шапка 48 dp с `☰`, «Ходят: …», уровень; доска по центру; карточка-ряд действий 48 dp: «Бросить кубики» (акцент), «Пропустить», «Отмена»; при конце партии — «Новая партия»; нижняя шторка с ручкой, строкой `StatusText`, шевроном и раскрываемыми «Подробностями»); `MenuOverlay` (затемнение + шторка: «Новая партия», настройки, «Закрыть»). Все кисти — `DynamicResource`; порядок стилей: `action` → `primary`, иначе `.action` перебивает акцент.
- [x] **Step 3:** `GameScreen.axaml.cs`: доска одна, переносится между `DesktopBoardHost` и `MobileBoardHost` (`MoveBoard`), переключение по `GameLayout.IsWide`; в мобильной раскладке `Board.Width = width`, `Height = MobileBoardHeight(width, высота ряда)` (обновляется по `SizeChanged` ряда и при сворачивании/разворачивании шторки); меню открывается/закрывается, «Подробности» переключаются с шевроном ▾/▴.
- [x] **Step 4:** `LayoutTests` обновлены (фон, индикатор ИИ, кнопка `primary`, адаптивность, компактная шапка/ряд/шторка/меню, статистика в разметке, `GameLayout`, ориентация Android).
- [x] **Step 5:** `dotnet test NardyEngine.sln -m:1` — `Nardy.Tests` 516 passed / 6 skipped, `Nardy.App.Tests` 190 passed / 0 failed; сборка решения — 0 предупреждений, 0 ошибок.

### Task 4: Горизонтальная ориентация Android (добавлено по требованию пользователя)
**Files:** `src/Nardy.App.Android/MainActivity.cs`, `tests/Nardy.App.Tests/LayoutTests.cs`.
- [x] **Step 1:** В атрибут `[Activity]` добавлено `ScreenOrientation = ScreenOrientation.Landscape`; в `OnCreate` — `RequestedOrientation = ScreenOrientation.Landscape`; тест `Android_приложение_работает_в_горизонтальной_ориентации`.
- [x] **Step 2:** Release на телефоне запущен физически в портрете — приложение открылось в ландшафте (`cur=2388x1080`, `artifacts/ui2-08-landscape.png`): доска слева, панель справа, «Подробности» и «Настройки» — раскрывашки, кнопки 48 dp, статистика и пипсы обновляются.

### Task 5: Проверка на устройстве и Desktop
- [x] **Step 1:** Release Android (AOT) собран и установлен. Скриншоты: портрет (до перехода на ландшафт) `ui2-01-portrait.png`, `ui2-02-rolled.png`, `ui2-03-thinking.png`, `ui2-05-details.png`, `ui2-06-menu.png`, тёмная тема `ui2-07-dark.png`; ландшафт `ui2-08-landscape.png`, `ui2-10-landscape-details.png`, `ui2-11-landscape-after-ai.png`.
- [x] **Step 2:** Анимация подтверждена кадрами: бросок кубиков — `ui2-anim-roll1.png` (грани 1-6), `ui2-anim-roll2.png` (4-5), финал `ui2-02-rolled.png` (1-3); в ландшафте — `ui2-l-roll1.png` (3-2) → `ui2-l-roll12.png` (4-1). Ход ИИ — `ui2-ai-f6.png`/`ui2-ai-f7.png` (шашки в полёте), в ландшафте `ui2-l-ai-f9.png` (промежуточное состояние) → `ui2-l-ai-f12.png` (финал). Партия: человек 2 полных хода, ИИ ответил (один ход ~5–12 с в Release на 10 кю).
- [x] **Step 3:** Desktop: `--smoke` → `SMOKE: OK`; `--render` светлая/тёмная OK (`ui2-render-light/dark.png`); окно `ui2-09-desktop.png` — панель 360 dp, пипсы 167/167, статистика в «Подробностях», зелёная акцентная кнопка.
- [x] **Step 4:** Logcat: `no fatals/app errors`. Записано в план и ответ пользователю.

### Task 6: Фиксация
- [x] **Step 1:** Коммит и `git log --oneline -3`.

---

## Результат

### Что сделано
1. **Анимации.** `BoardMotion.BuildSteps` разбирает разницу снимков на полёты шашек (пункт/бар/дом), `BoardView` проигрывает их по 240 мс через `DispatcherTimer` 16 мс и анимирует грань кубиков 650 мс (`DiceRollAnimation`). Подтверждено кадрами на телефоне: кубики меняют грани во время броска (человек и ИИ), шашки летят по одной (ИИ-ход).
2. **Статистика.** Вместо строки из нулей — реальные показатели: выброшено (из 15), на баре, в домашней зоне, пипсы (сколько очков осталось пройти), сбито шашек, ходов сделано, соперник/вариант/цвет. На старте коротких нард пипсы 167/167 и в доме 5/5 (не нули); после ходов значения меняются (на устройстве видели 163 и «Ходов сделано», сбитые/бар в тестах). Пипсы: Белые `n`, Чёрные короткие `25-n`, длинные — по `OwnNumber` (D-008), бар — 25.
3. **Раскладка как в Go-Engine.** Мобильный экран: компактная шапка 48 dp (`☰` меню, «Ходят: …» с индикатором, уровень), доска по центру на общем фоне (полная ширина, 1.5:1, но не выше доступного места), карточка-ряд действий 48 dp (`Бросить кубики` акцентная, `Пропустить`, `Отмена`; после конца партии — `Новая партия`), нижняя шторка с ручкой, строкой статуса и «Подробностями». Меню партии — шторка снизу: «Новая партия» и настройки (вариант, уровень, цвет, тема). Широкая раскладка (desktop / ландшафт телефона): доска слева, панель 360 dp справа (статус, кнопки, «Подробности» со статистикой, «Настройки партии»). Кнопки больше не занимают 65 % экрана.
4. **Горизонтальная ориентация.** Android-активность закреплена в ландшафте (`ScreenOrientation.Landscape` + `RequestedOrientation`), проверено на телефоне: приложение само открывается 2388×1080, доска слева во всю высоту, панель справа.

### Почему на телефоне «нет моделей ИИ»
- `LevelChooser` показывает нейроуровни (9 кю, 5 кю, 1 дан, 5 дан) только если `IEvaluatorProvider` вернул готовый оценщик. На Desktop `EvaluatorSetup` ищет папку `models/` рядом с exe/репозиторием и грузит ONNX (`short-wildbg.onnx` / пара contact+race) — `--smoke` пишет «Модель коротких нард загружена: …\models».
- В Android-голове `AppComposition` регистрирует пустой `EvaluatorProvider`; проект `Nardy.App.Android` не ссылается на `Nardy.AI.Onnx`/ONNX Runtime, файлы моделей в APK не входят, а у приложения нет доступа к папке `models` на компьютере. Поэтому на телефоне доступны только 30–10 кю, а подсказка про `models/short-wildbg.onnx` — общий текст `LevelChooser`. Для длинных нард модели нет нигде (D-007). Включение нейроуровней на Android — отдельная задача (подключить `Nardy.AI.Onnx`, ONNX Runtime под Android, положить модель ассетом в APK).

### Ответ: как проверялась сила соперника и почему кю/дан
- **Шкала.** `DifficultyLevel` (D-002) — 9 уровней, скопированных по названию шкалы из Go-Engine: 30, 25, 20, 15, 10, 9 кю, 5 кю, 1 дан, 5 дан; `RankKyu` (кю > 0, дан ≤ 0: 1 дан = 0, 5 дан = −4) — удобная одна числовая ось для сортировки и сравнения «кю/дан как в го». Это **метки механизма и параметров**, а не подтверждённые человеческие ранги.
- **Механизмы:** 30 кю — 100 % случайный ход; 25 кю — 60 % случайных + эвристика; 20 кю — 15 % случайных + эвристика; 15 кю — MCTS 400 playout; 10 кю — MCTS 800; 9 кю — нейро-MCTS 75 playout, глубина 1; 5 кю — 100/1; 1 дан — 150/2; 5 дан — 200/3.
- **Как измеряли** (`docs/superpowers/reports/calibration-2026-12-16.md`, `tests/Nardy.Bench`): матчи соседних уровней с фиксированными seed, обычно 40 партий (цвета чередуются, разные seed селекторов и кубиков), Elo-цепочка относительно 30 кю (старт 1500, K=32, поправка на длину матча); плюс ER — отклонение первого шага от одноплановой оценки сети wildbg на 28 позициях × 10 seed = 280 решений на уровень. D-016 исправил 15 кю (бюджет 200→400: 29:11 против 20 кю, +168 Elo; 10 vs 15 — 6:4).
- **Результаты (короткие):** Elo относительно 30 кю: 25 кю +436, 20 +737, 15 +905, 10 +975, 9 +1313, 5 +1278, 1 дан +1208, 5 дан +1208. Для длинных: 25 +147, 20 +255, 15 +325, 10 +605 (n=6).
- **Честные ограничения:** против людей сила **не измерялась** — это внутренняя относительная шкала; нейроуровни 5 кю / 1 дан / 5 дан не образуют возрастающей градации (дефекты К-2..К-4: 5 vs 9 — 45 %, 1 дан vs 5 кю — 40 %, 5 дан vs 1 дан — 50 %); часть замеров на малых выборках (n=2/6); ER не заменяет матчи. На Android нейроуровни недоступны, значит фактически на телефоне шкала заканчивается 10 кю.

### Проверка
- Тесты: `Nardy.Tests` 516 passed / 6 skipped; `Nardy.App.Tests` 190 passed / 0 failed (`AnimationTests` 10, `StatisticsTests` 7, `LayoutTests` 10, новые в `MainViewModelTests`).
- Сборка решения: 0 предупреждений, 0 ошибок; Desktop `--smoke` `SMOKE: OK`, `--render` светлая/тёмная OK; Release APK (AOT) на телефоне, ландшафт 2388×1080, logcat без FATAL.
