# Полный независимый аудит NardyEngine — 16.12.2026

**Статус:** завершён.
**Принцип:** «нет вывода — нет утверждения». Все числа и статусы ниже получены командами в этой среде; где проверка не выполнялась — это сказано прямо.

---

## 0. Окружение и репозиторий (часть 0)

| Проверка | Факт |
|---|---|
| `git config user.name` / `user.email` | `suoza` / `suoza089@gmail.com` (заданы, личность не выдумывалась) |
| Git | `git version 2.44.0.windows.1`; ветка `main`; первый коммит `f759ea2 chore: initial NardyEngine import (Core, AI, ONNX wildbg, Avalonia, Android head)` |
| `.gitignore` | `bin/`, `obj/`, `.vs/`, `.dotnet-home/`, `*.user`, `TestResults/`, `artifacts/`, `Microsoft/`, `NuGet/`, `.gigatool/`, `**/AvaloniaUI/BuildServices/`; `models/*.onnx` не игнорируются; исходники не скрыты |
| `NuGet.Config` | только `nuget.org` (`<clear/>` + `https://api.nuget.org/v3/index.json`), машинных путей нет |
| `models/` | `short-wildbg.onnx` (751 443), `short-wildbg-contact.onnx` (751 989), `short-wildbg-race.onnx` (732 651), `README.md`; других крупных бинарников нет; `short.onnx`/`long.onnx` отсутствуют штатно (контракт 03/D-007) |
| SHA-256 моделей | совпадают с `models/README.md`: `E4612461…6C04`, `571EC427…235A`, `38CD6227…7AB1` |
| «Текстовый документ.txt» | был пустой (0 байт), удалён |
| `ScratchWildbg.cs` и временные файлы | не найдено |
| ADB | уже был установлен ранее через winget (`Google.PlatformTools 37.0.4`, источник `dl.google.com`, хеш проверен); `adb version` → 1.0.41 / 37.0.4-17106620; `adb devices` → `WKUYD22914002755	device`; `PATH` пользователя обновлён ранее. Переустановка не потребовалась, `C:\Android` не создавался |
| Устройство | Android 12 (SDK/API 31), модель `CTR-LX1` (API 34 на устройстве нет) |

Первый коммит до аудита имел русское сообщение и хеш `dde94e6`; по заданию сообщение переоформлено на `chore: initial NardyEngine import (...)` (`.gitignore`, `NuGet.Config`, модели — в коммите).

---

## 1. Базовые команды (часть 1)

```
dotnet --list-sdks
8.0.428 [C:\Program Files\dotnet\sdk]
10.0.404 [C:\Program Files\dotnet\sdk]

dotnet workload list
android 34.0.154/8.0.100 | ios 18.0.8319/8.0.100 | maccatalyst 18.0.8319/8.0.100 | maui-windows 8.0.100/8.0.100
```

```
dotnet build NardyEngine.sln --no-incremental -m:1
  Сборка успешно завершена.
    Предупреждений: 0
    Ошибок: 0
  Прошло времени 00:00:04.76

dotnet test NardyEngine.sln -m:1
  Nardy.Tests:    не пройдено 0, пройдено 515, пропущено 6, всего 521, 1 m 3 s
  Nardy.App.Tests: не пройдено 0, пройдено 140, пропущено 0, всего 140, 534 ms
```

**Сверка с заявленным:** Nardy.Tests 515 passed / 6 skipped и Nardy.App.Tests 140 passed — **совпадает**. Сборка без предупреждений (0 warnings, 0 errors), NU1603 нет.

После исправлений аудита: `dotnet build NardyEngine.sln -m:1` → 0 предупреждений / 0 ошибок (3.81 с);
`dotnet test NardyEngine.sln -m:1 --no-build` → Nardy.Tests **515 passed / 6 skipped**, Nardy.App.Tests **141 passed** (добавлен 1 тест темы AppCompat).

### Пропущенные тесты (6)

| Тест | Причина (`Skip`) | Ожидаемо? |
|---|---|---|
| `Nardy.Tests.OnnxEvaluatorTests.Настоящая_модель_short_onnx_даёт_оценку_в_диапазоне` | «Файл models/short.onnx не найден: обученной модели в репозитории пока нет.» | да — контракт 03, `short.onnx` отсутствует; модели wildbg к этим тестам не относятся |
| `Nardy.Tests.OnnxEvaluatorTests.Настоящая_модель_short_onnx_загружается` | то же | да |
| `WildbgStrengthTests.Пара_сетей_против_эвристической_оценки_на_уровне_один_дан` | «Долгая диагностика силы: задайте NARDY_STRENGTH=1.» | да — ~3 мин, модели найдены |
| `WildbgStrengthTests.Единая_сеть_против_эвристической_оценки_на_одинаковом_поиске_девять_кю` | то же | да |
| `WildbgStrengthTests.Пара_сетей_против_эвристической_оценки_на_старших_уровнях` | то же | да |
| `WildbgStrengthTests.Пара_сетей_против_эвристической_оценки_на_одинаковом_поиске_девять_кю` | то же | да |

Модельные `[WildbgModelFact]` тесты (16 шт.) в списке пропусков отсутствуют → выполняются при наличии трёх `models/short-wildbg*.onnx`.

---

## 2. Аудит по слоям (часть 2)

### 2.1. Инфраструктура

| Заявлено | Проверено | Результат | Примечание |
|---|---|---|---|
| `NardyEngine.sln`; Android вне sln | 7 проектов, 0 упоминаний Android | OK | |
| `global.json` 8.0.428, rollForward latestFeature | `global.json:2` | OK | |
| `src/Directory.Build.props`: net8.0, Nullable, ImplicitUsings, TreatWarningsAsErrors, GenerateDocumentationFile, LangVersion 12 | `src/Directory.Build.props:5-10` | OK | `RootNamespace=Nardy.Core` задан глобально, не переопределён у AI/Onnx/Android — наблюдение |
| CPM, версии только в `Directory.Packages.props`, `PackageReference` без Name | `src/Directory.Packages.props:5` + 12 `PackageVersion`; `Version=` в csproj — 0 | OK | |
| `tests/Directory.*.props` | импортируют `src` | OK | |
| Запрещённые пакеты (Moq, Headless, CommunityToolkit, AutoMapper, MediatR, FluentValidation, Mapster, ORM) | grep — 0 | OK | |
| PROJECT.md перечисляет все пакеты | `PROJECT.md:16` — `Microsoft.Extensions.TimeProvider.Testing` не используется; не указаны `Microsoft.NET.Test.Sdk 17.11.1`, `xunit.runner.visualstudio 2.8.2`, у `xunit 2.9.2` нет D-xxx | расхождение | PROJECT.md исправлен (`97b8183`); D-xxx для тестовых пакетов по-прежнему отсутствуют |
| Границы слоёв (`Core ← AI ← Problems ← App`) | `Core` ← System; `AI` → Core; `AI.Onnx` → Core, AI; `App` → Core, AI; `Desktop` → Core, AI, AI.Onnx, App; `Android` → App; `Nardy.Tests` → Core, AI, AI.Onnx (не App); `Nardy.App.Tests` → Core, App | расхождение | проекта `Nardy.Problems` нет вовсе (нет в sln и на диске), хотя объявлен в `AGENTS.md:28` и `backend.md:14`; `Nardy.App.Android` без ссылки на `Nardy.AI.Onnx` (см. дефект D-3) |
| `Nardy.App` ↛ `Nardy.AI.Onnx`, `Nardy.Tests` ↛ `Nardy.App` | csproj + архитектурные тесты | OK | |
| `NuGet.Config` без машинных путей | только nuget.org | OK | |
| Корневой `Directory.Packages.props` | 0 байт | дефект (низкий) | удалён (`954c392`) |

### 2.2. Nardy.Core

| Заявлено | Проверено | Результат | Примечание |
|---|---|---|---|
| Типы: Enumeration, PlayerColor, NardyVariant, GameStatus, DifficultyLevel, Result/Result<T>, Unit, DomainException, Point, Dice, Move, MoveResult, Board, IRules, ShortRules, LongRules, IMoveGenerator, ShortMoveGenerator, LongMoveGenerator, StepSearchMoveGenerator, GameState | все найдены (сигнатуры/строки — в отчёте субагента) | OK | `Score` из `backend.md:30` в Core отсутствует — наблюдение |
| `Board`: плоский `sbyte[]`, иммутабельный API, `Clone()`/`MakeMove()`, массив наружу не отдаётся | `Board.cs:31` `private readonly sbyte[] _cells`; `ApplyMove` → `Clone()+MakeMove`; `CellCount = Point.Count + 8` = **32** (28 базовых + 4 головы D-008) | расхождение (doc) | комментарий `Board.cs:8` говорил `sbyte[28]` — исправлен (`1123b45`); `Board.cs:122` — лишнее присваивание (мелочь, не исправлено) |
| `ShortRules.closedPointBlocksPassage`: строгий по умолчанию в Core, `false` в App (D-010) | `ShortRules.cs:20-23` `: this(true)`; `GameRulesFactory.cs:11` `new ShortRules(false)`; тесты обоих режимов + эквивалентность | OK | |
| Правила коротких: бар, закрытый пункт, взятие, больший кубик, дубль=4, выбрасывание, пропуск, перепрыгивание при `false` | реализация и тесты подтверждены | OK | нюанс: `AllInHome` не проверяет `TotalCheckers==15` (эквивалентно для корректных позиций) |
| Правила длинных (D-008): геометрия 24→1/12→13, нет взятия, запертая шашка, одна с головы (дубли 3/4/6 на первом), блок 6 без шашки впереди | `LongRules.cs`, `LongMoveGenerator.cs`, тесты `LongRules*` | OK | |
| `GameState`: IRules, игрок, кубики, статус, легальные ходы, пропуск, без ветвлений по варианту | `GameState.cs`; `CoreVariantIndependenceTests` | OK | |
| Тесты Core: позиции из NARDY_RULES, русские имена, 1 assert, детерминизм, LayerBoundaryTests, начальная расстановка | 266 тест-кейсов Core+архитектура, имена с русскими сценариями (смешение с латинскими идентификаторами — формальное замечание) | OK | |
| Grep Core: нет DateTime/Stopwatch/Random без seed/логов/enum/int[,]/public полей/async void/.Result/.Wait | 0 нарушений | OK | `public const`/`static readonly` Enumeration — не изменяемые поля |

### 2.3. Nardy.AI

| Заявлено | Проверено | Результат | Примечание |
|---|---|---|---|
| Ссылки только Core/System, без пакетов, без ONNX/UI | `Nardy.AI.csproj:9`; grep — 0 | OK | упоминания ONNX только в XML-комментариях |
| IPositionEvaluator + IsReady; HeuristicEvaluator; LongHeuristicEvaluator | найдены | OK | |
| 7 селекторов (Random, Heuristic, Mixed, Mcts, NeuralMcts, LongHeuristic, LongMcts) | все есть, синхронные `SelectMove` | OK | |
| AiFactory: `Create(variant, level, evaluator, random)` и `Create(level, evaluator, random, rules = null)`; DomainException при NeuralNetworkRequired без готового оценщика; длинные — тоже DomainException (D-007) | `AiFactory.cs:31,44,61-67`; тесты `AiFactoryTests`, `LongAiFactoryTests` | OK | |
| MCTS: playout-бюджет, 24 хода, UCB1, детерминизм при seed, Random снаружи | `MctsMoveSelector.cs:8,13,56,79`, `BanditStatistics.cs`; `new Random(` в AI = 0 | OK | |
| Таблица уровней: 30 кю случайный; 25 — 60%; 20 — 15%; 15/10 — MCTS 200/800; 9 — 1/75; 5 кю — 1/100; 1 дан — 2/150; 5 дан — 3/200; всего 9 | `DifficultyLevel.cs:15-39`; smoke показывает ровно 9 уровней; «3 дан» нет | OK | Id уровней не монотонны (Novice=1, Learner=7, Beginner=2, …) — наблюдение |
| Матчи: 20 vs 30 — 99/100; 15 vs 30 — 9/10; длинные 20 и 10 партий | тесты задают пороги **55/100** и **7/10**, длинные 14/20 и 7/10; сам счёт 99/100 и 9/10 тестом не проверяется | расхождение (информационное) | заявленные результаты в планах не опровергнуты, но и не подтверждены тестом — пороги ослаблены |
| `ShortMoveGeneratorEquivalenceTests` (эквивалентность быстрого генератора перебору) | есть, оба режима | OK | |
| Grep AI | DateTime/Stopwatch/логи/async/.Result/catch пустой/enum/new Random — 0 | OK | |

### 2.4. Nardy.AI.Onnx и модели

| Заявлено | Проверено | Результат | Примечание |
|---|---|---|---|
| Ссылки Core, AI, `Microsoft.ML.OnnxRuntime` 1.23.2 (CPM, D-006, PROJECT) | `Nardy.AI.Onnx.csproj:9-10,14`; CPM 1.23.2; `DECISIONS.md:69,76`; `PROJECT.md:18` | OK | |
| `OnnxEvaluator` [N,198]→[N,1], `PositionEncoder`, `ModelProfile`, `LoadModel → Result<Unit>`, сохранение прежней модели при неудачной перезагрузке, `IsReady` | `OnnxEvaluator.cs:19,24,72,87`; тесты 24 | OK | сообщение об ошибке формы не содержит найденную форму, хотя `03-onnx-contract.md:60-61` требует — низкое расхождение (не исправлено); `LoadModelForVariant` на пустой путь бросает `ArgumentException` (тесты закрепляют) |
| Wildbg: `WildbgPositionEncoder` 202/186, `WildbgOnnxEvaluator` 1−win(), три профиля, `HasModelFiles`, пара предпочтительнее 0008 | `WildbgPositionEncoder.cs:12,15,38,63,94`; `WildbgOnnxEvaluator.cs:22,30,44,61,98`; `ModelProfile.cs:15,18,21`; `LoadFromDirectory` выбирает пару | OK | |
| Спецификация 06: заголовки целые, нет битых символов | `06-wildbg-contract.md:94` `## 9. Привязка…`; control/`U+FFFD`/BOM — нет | OK | открытый пункт §8.2 (эталоны из `contact.csv`) не закрыт — эталоны получены прогоном onnxruntime |
| models/ + README (источник, CC0, SHA-256); сверить SHA-256 | совпадает; размеры совпадают | OK | |
| Тесты: эталонные значения энкодера, wrong-shape, отсутствие файла → Result, детерминизм, старт 0.473254 (единая) / 0.460801 (пара) | `WildbgOnnxEvaluatorTests.cs:10-11,247-252,291-296`; `OnnxEvaluatorTests.cs:7-56`; `PositionEncoderTests`, `WildbgPositionEncoderTests` (37) | OK | `${ModelProfileTests}` не проверяет три wildbg-профиля напрямую — мелочь |
| В Core и AI нет упоминаний ONNX Runtime | grep — 0 | OK | |
| Тесты с моделями выполняются | 16 `[WildbgModelFact]` не в пропусках | OK | 2 `[ModelFact]` пропущены (нет `short.onnx` — контракт 03) |

### 2.5. Nardy.App, Desktop, Android

| Заявлено | Проверено | Результат | Примечание |
|---|---|---|---|
| Проекты `Nardy.App`, `Nardy.App.Desktop`, `Nardy.App.Tests`; Android вне sln | есть; sln 0 упоминаний Android | OK | |
| Пакеты Avalonia 11.3.23 (Desktop/Skia/Themes.Fluent/Android), SkiaSharp 2.88.9, DI/Logging 8.0.1; D-009/D-012 | CPM + csproj + `DECISIONS.md:124-128,172` | OK | |
| `AppComposition.CreateAppBuilder(IServiceProvider)` — одна фабрика MainViewModel; Desktop и Android используют её; IServiceProvider не передаётся в VM/Views | `AppComposition.cs:42-47`; `Program.cs:70-72`; `MainActivity.cs:29`; `ArchitectureTests` | OK | |
| `NardyApplication.axaml.cs`: Classic → MainWindow; SingleView → GameScreen | `NardyApplication.axaml.cs:22-30` | OK | |
| GameScreen: доска + кнопки; MainWindow: меню/настройки/файлы + GameScreen | `GameScreen.axaml:49-52` — «Новая партия», «Бросить кубики», «Пропустить ход», «Отмена хода»; настройки (вариант/уровень/цвет/тема) в GameScreen; `MainWindow.axaml:7` — только `<GameScreen/>`; меню/файлов/SGF в коде нет | расхождение | ожидание чек-листа «меню/настройки/файлы» не выполнено; это не аудит-исправление, зафиксировано |
| MainViewModel: цвет (сохраняется, при Чёрных первый ход ИИ), выбор шашки/цели, дубль 4 шага, больший кубик, пропуск, отмена к началу своего хода, ИИ на копии в `Task.Run`, применение через `IUiDispatcher.Post`, устаревший результат игнорируется | `MainViewModel.cs:189-198,279,285-287,317-326,344-379,423-449,480,509-522,651-702,706-709`; тесты `MainViewModel*` | OK | |
| LevelChooser: скрывает нейроуровни без готового оценщика, сброс на 10 кю, подписи «N кю»/«N дан», точные подсказки и тест `LevelChooserHintTests`, длинные — своя подсказка (D-007) | `LevelChooser.cs:22-23,28-51,78-82`; `LevelChooserHintTests.cs`; `DifficultyLevel.cs:72-73` | OK | |
| BoardPainter/BoardView/BoardLayout: Skia, кубики точками, подсветки (выбор/цели/последний ход), палитры, бар, дом, 5+, масштаб | `BoardPainter.cs`, `BoardView.cs:59-64`, `BoardPalette.cs`; `BoardRenderTests` | OK | |
| SettingsStore: JSON `%APPDATA%\NardyEngine`, Result при ошибках, значения по умолчанию + лог, хранит вариант/уровень/цвет/тему | `SettingsStore.cs:35-57,72-82`; `AppSettings.cs:11-18`; `Program.cs:21-23`; тесты `SettingsStoreTests`, `MainViewModelSettingsTests` | OK | |
| Логи: файловый провайдер в Desktop, `[LoggerMessage]` на русском, в Core/AI логов нет | `FileLoggerProvider.cs`, `DesktopLog.cs`, `MainViewModelLog.cs`; grep Core/AI — пусто | OK | на Android файловый провайдер не регистрируется (D-011: «Android-голова даёт… свой провайдер журнала») — дефект D-3 |
| Диагностика `--smoke`, `--render <path>`, `--dark`, коды выхода | `Program.cs:18-48`; `SmokeCheck.cs:81-82`; `RenderCheck.cs:57-67`; проверено реально (см. §3) | OK | коды 1/2 не описаны в `docs/05-development.md` — мелочь |
| Тесты App 140 | 126 методов / 140 кейсов (после аудита 141) | OK | |
| Android: csproj net8.0-android34.0, ApplicationId ru.nardyengine.app, min 23, label «Нарды», MainActivity с CreateAppBuilder | `Nardy.App.Android.csproj:7,9,11`, `AndroidManifest.xml:2-4`, `MainActivity.cs` | OK | устаревшие комментарии «не собирался» в csproj/MainActivity — мелочь |
| Android: тема AppCompat | до аудита отсутствовала → падение при старте; исправлено `58bfe9b`, проверено на устройстве | дефект (высокий) | см. §4 |

### 2.6. Документы и процессы

| Заявлено | Проверено | Результат | Примечание |
|---|---|---|---|
| DECISIONS: номера без пропусков, D-001..D-015; D-015 [ОТМЕНЕНО] → D-012; D-012 обновление 16.12.2026; D-008 подтверждено; D-010; D-013; D-011; D-009 | 15 заголовков без пропусков; D-015 `:207-209` → D-012; обновления `:178,:185,:209`; статусы на месте | OK | у D-002..D-005 нет строки «Статус»; исторические устаревшие фразы (D-002 старая сигнатура, D-003 «две модели», D-013 «Android не проверялся») — замечание |
| DECISIONS без битых символов | `:174-175` была потеряна `r` в `release.yml` и `v` заменён на U+000B | дефект (низкий) | исправлено `ebd201b`, control-символов не осталось |
| NARDY_RULES приведён к D-008 и D-010 | `NARDY_RULES.md:13,20-27` | OK | |
| docs/05-development: Android-раздел (SDK 8, workload, API 34, nuget.org), ограничение отмены, команды check | есть, но были устаревшие «Android (не собирался)», «publish не проверена», «тесты пропускаются» | расхождение | актуализировано `97b8183` |
| PROJECT.md: стек, команды, платформы, статус Android | был устаревшим (модели «не в git», Android «не собирался», лишний TimeProvider.Testing) | расхождение | исправлено `97b8183` |
| specs/plans: у каждого раздел «Результат» | есть у 05a, 05b, 05c-android-revert, 06b, 06c, 03 («Результаты»), 04 («Итоги»), 02 (§7 «Итоги»); нет у 01-short-core-plan, 05c-android-fix, 05c-android-lifetime, 05c-android-packaging, 05c-finish, 05d, 06a, 07-env-git-setup; у specs — ни у одного | расхождение | не исправлялось (исторические отчёты); `05a` помечен «перезаписан»; `02-short-ai-heuristics.md` содержит только §7 (ссылки на §2.4/§5 висят) — дефект документации |
| `01-short-core-spec.md` | строка 119 — литеральные `` `n `` вместо переносов, сломан заголовок приложения | дефект (низкий) | исправлено `eff219c` |
| `06-wildbg-contract.md` | заголовки и символы в порядке | OK | |
| check.ps1 (-SkipTests, -SkipRender, -Restore, -Incremental; сплаттинг), check.sh | флаги и сплаттинг корректны; реальный прогон `check.ps1 -Restore` пройден | OK | restore в скриптах без `-m:1`, а `docs:57` требует `-m:1` для всех команд — мелочь |
| ci.yml / release.yml | ci: Ubuntu/Windows + android job (setup-dotnet 8.0.x, Java 17, workload android, API 34, continue-on-error: true); release: тег v*, 4 RID, --smoke, setup-dotnet 8.0.x, Android не собирает | OK (статически) | не запускались (нет GitHub-репозитория) |
| Grep-свип по стоп-листу всего src | async void, .Result/.Wait (кроме `ManualResetEventSlim.Wait` в `SmokeCheck.cs:74` — не Task), пустой catch, DateTime.Now/UtcNow, Stopwatch, new Random() без seed, enum для запрещённых типов, int[,], public поля, логи в Core/AI, машинные пути/секреты — не найдено | OK | |
| Битые ссылки в документации | `prompts.md` (упоминается только глобальным AGENTS вне проекта), `docs/00-setup.md`, `docs/08-known-issues.md` отсутствуют; файлов этих в проекте нет | замечание | не дефект кода |

---

## 3. Проверка Desktop (часть 3)

```
.\check.ps1 -Restore
  ...
  Пройден! : не пройдено 0, пройдено 515, пропущено 6, всего 521 — Nardy.Tests
  Пройден! : не пройдено 0, пройдено 140, пропущено 0, всего 140 — Nardy.App.Tests
  == smoke
  Модель коротких нард загружена: D:\Harness\Work\NardyEngine\models
  Уровни (Короткие нарды): 30 кю, 25 кю, 20 кю, 15 кю, 10 кю, 9 кю, 5 кю, 1 дан, 5 дан
  Уровни (Длинные нарды): 30 кю, 25 кю, 20 кю, 15 кю, 10 кю
  ...
  SMOKE: OK
  == render
  RENDER: D:\Harness\Work\NardyEngine\artifacts\check.png (93708 байт, 1100x660)
  ПРОВЕРКА ПРОЙДЕНА          (exit 0)
```

```
Nardy.App.Desktop --smoke            → SMOKE: OK, exit 0
Nardy.App.Desktop --render artifacts\audit-board-light.png      → 93708 байт, 1100x660, exit 0
Nardy.App.Desktop --render artifacts\audit-board-dark.png --dark → 97497 байт, 1100x660, exit 0
```

Визуально на PNG: доска 24 пункта (подписи 1–24), бар по центру, шашки двух цветов,
четыре кубика «5-5» точками, подсветка выбранной шашки (пункт 13) и зелёные цели (пункт 8);
светлая и тёмная палитры различаются. Нумерация/подсветка/бар/дом/кубики-точки — на месте.

**Без моделей** (копия `bin\Debug\net8.0` в `%TEMP%\audit-nomodels`, `models/` удалена):
```
Модель коротких нард не найдена (models/short-wildbg.onnx): нейросетевые уровни скрыты.
Уровни (Короткие нарды): 30 кю, 25 кю, 20 кю, 15 кю, 10 кю
Уровни (Длинные нарды): 30 кю, 25 кю, 20 кю, 15 кю, 10 кю
...
SMOKE: OK   (exit 0)
```
Поведение соответствует ожиданию: нейроуровни 9 кю и выше скрыты.

**Publish Desktop:**
```
dotnet publish src\Nardy.App.Desktop -c Release -r win-x64 --self-contained -m:1 -o artifacts\publish-win
  ... Nardy.App.Desktop -> D:\Harness\Work\NardyEngine\artifacts\publish-win\
artifacts\publish-win\Nardy.App.Desktop.exe --smoke
  Модель коротких нард загружена: D:\Harness\Work\NardyEngine\models
  Уровни (Короткие нарды): 30 кю, 25 кю, 20 кю, 15 кю, 10 кю, 9 кю, 5 кю, 1 дан, 5 дан
  ...
  SMOKE: OK   (exit 0)
```
(Примечание: опубликованный exe лежит под `artifacts\publish-win`, поэтому находит
`models/` поднятием вверх до корня репозитория; отдельная публикация без `models/`
покажет скрытые нейроуровни.)

---

## 4. Проверка Android на реальном телефоне (часть 4)

- `adb devices` → `WKUYD22914002755	device`; Android 12 (API 31), `CTR-LX1`.
- `dotnet build src\Nardy.App.Android -c Debug -t:Run -m:1` — сборка успешна (0 ошибок; 3 предупреждения JAVAC на первом прогоне — не критично).
- **До исправления**: приложение падало при старте стабильно (воспроизведено дважды, PID 30975 и 31491):
```
FATAL EXCEPTION: main
Process: ru.nardyengine.app, PID: 31491
java.lang.RuntimeException: Unable to start activity ComponentInfo{ru.nardyengine.app/...MainActivity}:
java.lang.IllegalStateException: You need to use a Theme.AppCompat theme (or descendant) with this activity.
  at androidx.appcompat.app.AppCompatDelegateImpl.createSubDecor(...)
  at androidx.appcompat.app.AppCompatActivity.setContentView(...)
  at ...AvaloniaActivity.onCreate(...)
```
- **Причина (systematic-debugging):** `MainActivity : AvaloniaMainActivity` → `AvaloniaActivity` → `AppCompatActivity`;
  в `AndroidManifest.xml` нет `android:theme`, в `[Activity]` нет `Theme = ...`, `Resources/values/styles.xml` нет.
  `Avalonia.Android 11.3.23` зависит от `Xamarin.AndroidX.AppCompat 1.6.1.5` → тема `Theme.AppCompat.NoActionBar` доступна.
- **Исправление по TDD:** тест `LifetimeTests.Android_активность_имеет_тему_AppCompat` (красный до правки) →
  `Theme = "@style/Theme.AppCompat.NoActionBar"` в `[Activity]` `MainActivity.cs` → тест зелёный; коммит `58bfe9b`.
- **После исправления:** `dotnet build ... -t:Run` → PID 31492, foreground `ru.nardyengine.app/...MainActivity`, новых `FATAL` нет.
- **Скриншоты:**
  - `artifacts/android-01-launch.png` — приложение запустилось; в портрете виден экран с контролами (вариант «Короткие нарды», уровень «10 кю», подсказка о `models/short-wildbg.onnx`, цвет «Белые», тема «Светлая», кнопки «Новая партия», «Бросить кубики», «Пропустить ход», «Отмена хода», статус «Ходят: Белые», «Кубики не брошены»). **Доска сжата в узкую полоску слева** — дефект вёрстки (см. D-2).
  - `artifacts/android-02-dice.png` — после тапа «Бросить кубики»: статус «Кубики: 3-4», «Выберите шашку», кнопка «Бросить кубики» стала неактивной → взаимодействие работает.
  - `artifacts/android-03-landscape.png` — после поворота в ландшафт (`user_rotation 1`): доска отрисовывается корректно (шашки, кубики 3-4 точками, бар), PID тот же → поворот не роняет приложение.
  - `artifacts/android-04-select.png` — тап по шашке в пункте 13: жёлтая подсветка выбранной шашки, зелёные цели в пунктах 9 и 10.
  - `artifacts/android-05-move.png` — тап по пункту 9: шашка перешла 13→9 (подсветка последнего хода), кубик 4 погашен, остался кубик 3. Ход выполнен.
  - Поворот обратно (`user_rotation 0`, `accelerometer_rotation 1`) — PID 31492 жив, падений нет.
- **Release APK:** `dotnet publish src\Nardy.App.Android -c Release -f net8.0-android34.0 -p:AndroidPackageFormat=apk -m:1` →
  `src\Nardy.App.Android\bin\Release\net8.0-android34.0\ru.nardyengine.app-Signed.apk` — **44 954 105 байт** (и копия в `publish\`).

---

## 5. Найденные дефекты

| ID | Severity | Дефект | Исправлен? |
|---|---|---|---|
| D-1 | **Высокий** | Android: отсутствует тема AppCompat → `IllegalStateException` и падение при старте | **да**, `58bfe9b` (+ тест, проверено на устройстве) |
| D-2 | **Средний** | Android, портрет: `GameScreen.axaml` `ColumnDefinitions="*,320"` — колонка 320 dp при логической ширине ~392 dp оставляет доске ~72 dp (виден узкий «огрызок»). В ландшафте корректно. Гипотеза: фиксированная ширина сайдбара; варианты — адаптивная раскладка (в узком окне контролы под доской), либо ограничение portrait→landscape. Это изменение вёрстки — без команды владельца не правилось | нет |
| D-3 | **Средний** | Android-голова не подключает `Nardy.AI.Onnx` (нет ProjectReference `Android.csproj:19`), не регистрирует оценщик и файловый лог-провайдер (`MainActivity.cs:26-29` — только `ISettingsStore`): нейроуровни на Android всегда скрыты, журнал не пишется. Расходится с `backend.md` §1 (головы ← App, AI.Onnx) и D-011 («свой провайдер журнала») | нет (требует решения/объёма) |
| D-4 | Средний (doc) | `PROJECT.md`: устаревшие «модели не в git», «Android не собирался», неиспользуемый `Microsoft.Extensions.TimeProvider.Testing`, не указаны `Microsoft.NET.Test.Sdk` / `xunit.runner.visualstudio` | частично: `PROJECT.md` обновлён `97b8183`; D-xxx для тестовых пакетов отсутствуют — не исправлено |
| D-5 | Средний (архитектура/док) | Проекта `Nardy.Problems` нет, хотя объявлен в `AGENTS.md:28`, `backend.md:14` | нет (отчёт) |
| D-6 | Низкий (doc) | `DECISIONS.md:174-175`: потеряна `r` в `release.yml`, U+000B вместо `v` в теге `v*` | **да**, `ebd201b` |
| D-7 | Низкий (doc) | `01-short-core-spec.md:119`: литеральные `` `n `` вместо переносов, сломан заголовок приложения | **да**, `eff219c` |
| D-8 | Низкий (doc) | `Board.cs:8`: комментарий `sbyte[28]` vs фактический `sbyte[32]` (28 + 4 ячейки головы) | **да**, `1123b45` |
| D-9 | Низкий (doc) | `WildbgModels.cs`: устаревшие комментарий/Skip «модели в git не хранятся» | **да**, `a6e6770` |
| D-10 | Низкий (doc) | `docs/05-development.md`: устаревшие «Android (не собирался)», «publish не проверена», «тесты пропускаются» | **да**, `97b8183` |
| D-11 | Низкий | Корневой `Directory.Packages.props` 0 байт — мёртвый файл, риск отключения CPM при проекте в корне | **да**, `954c392` |
| D-12 | Низкий (doc) | Спецификация 03 §5: сообщение об ошибке формы не содержит найденную форму/тип (только ожидаемую) | нет |
| D-13 | Низкий | `LoadModelForVariant`/`LoadFromDirectory` бросают `ArgumentException` на пустой путь, хотя спеки 03/06 говорят «все отказы — Result» (тесты закрепляют исключение) | нет |
| D-14 | Низкий (doc) | `02-short-ai-heuristics.md` содержит только §7, §§1–6 утрачены; многие планы без раздела «Результат» | нет (зафиксировано) |
| D-15 | Низкий (doc) | `docs/superpowers/plans/05d-device-run.md` указывал старый хеш `dde94e6` и Task 5 `[ ]` | **да**, исправлено в этом же коммите отчёта |
| D-16 | Низкий | `MainWindow.axaml` содержит только `GameScreen`; меню/файлов/SGF нет (ожидание чек-листа «меню/настройки/файлы») | нет (дизайн) |
| D-17 | Инфо | `MatchTests` проверяет пороги 55/100 и 7/10, а не заявленные результаты 99/100 и 9/10 | нет (отчёт) |
| D-18 | Инфо | `DifficultyLevel.Id` немонотонны (1,7,2,8,3,9,4,5,6) — не ошибка `Enumeration`, но вводит в заблуждение | нет |
| D-19 | Инфо | `Board.cs:122` — лишнее присваивание перед перезаписью; `check.ps1/sh` restore без `-m:1` при требовании в docs; коды выхода 1/2 не описаны | нет |
| D-20 | Инфо | У `D-002..D-005` нет строки «Статус»; в D-012/D-013/D-015 остались исторические устаревшие фразы; `06-wildbg-adapter.md` «реализация не начата» | нет |

---

## 6. Не проверено и почему

- **CI на GitHub и release-workflow** — нет удалённого репозитория/запуска; `ci.yml`/`release.yml` проверены только статически.
- **Android CI job** — не запускался.
- **API 34 на устройстве/эмуляторе** — телефон работает на Android 12 (API 31); APK собирается под `targetSdk 34`, запуск на API 34 не проверялся.
- **iOS, osx/linux RID** — Windows-среда; проекта iOS нет.
- **`WildbgStrengthTests`** — требуют `NARDY_STRENGTH=1` и ~3 мин; пропущены (4 skipped).
- **Тесты контракта 03 с настоящей `models/short.onnx`** — файла модели нет (2 skipped).
- **Сила 5 дан против человека** — субъективная проверка, не выполнялась.
- **Сборка release-вариантов Desktop под linux/osx и установка APK на API 34** — не выполнялись.
- **Поведение с реальным пальцем/мультитачем** — проверено `adb shell input tap`; аппаратный ввод не проверялся.
- **Отсутствующие документы** `prompts.md`, `docs/00-setup.md`, `docs/08-known-issues.md` — их просто нет в проекте (не дефект кода).

---

## 7. Отступления от правил, допущенные ранее

- В прошлых этапах субагенты, судя по документам, не раздавались; в этом аудите разведка раздавалась (explore-субагенты: документация, инфраструктура, Core, AI, ONNX, App/Android/доки).
- План `05a-avalonia-shell.md` был случайно перезаписан и восстановлен по отчёту (помечено в самом файле).
- `02-short-ai-heuristics.md` усечён до §7; ссылки на §2.4/§5 висят.
- Первый коммит в ходе настройки (до аудита) имел другое сообщение и хеш `dde94e6`; в аудите переоформлен на требуемое `chore: initial NardyEngine import (...)` (`f759ea2`).
- `docs/superpowers/plans/07-env-git-setup-plan.md` и спека 07 не обновлялись по статусам после выполнения (чекбоксы `[ ]` остались) — исторический хвост; в аудите не менялись.
- `AGENTS.md` таблица слоёв не перечисляет фактические `Nardy.AI.Onnx`, `Nardy.App.Desktop`, `Nardy.App.Android`, `Nardy.App.Tests` и упоминает несуществующий `Nardy.Problems`.
- `docs/05-development.md` и `PROJECT.md` содержали устаревшие фрагменты (исправлены в аудите, см. D-4/D-10).

---

## 8. Исправления (коммиты)

| Коммит | Что |
|---|---|
| `58bfe9b` | `fix(android): задать тему AppCompat для MainActivity` (+ тест `LifetimeTests.Android_активность_имеет_тему_AppCompat`) |
| `ebd201b` | `docs: исправить повреждённую строку D-012 (release.yml, тег v*)` |
| `eff219c` | `docs: восстановить переносы и заголовок приложения в спецификации 01` |
| `97b8183` | `docs: актуализировать PROJECT.md и 05-development.md (модели в git, Android, публикация)` |
| `1123b45` | `docs(core): исправить комментарий о размере хранилища Board (sbyte[32])` |
| `a6e6770` | `docs(tests): убрать устаревшие упоминания моделей вне git` |
| `954c392` | `chore: удалить пустой корневой Directory.Packages.props` |

После всех исправлений: `dotnet build NardyEngine.sln -m:1` — 0 предупреждений / 0 ошибок (3.81 с);
`dotnet test NardyEngine.sln -m:1 --no-build` — Nardy.Tests 515 passed / 6 skipped, Nardy.App.Tests 141 passed.
