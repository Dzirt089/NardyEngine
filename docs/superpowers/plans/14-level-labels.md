# 14 — подписи уровней: разряд ЕВСК (ориентир) / описание

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans or superpowers:subagent-driven-development. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** заменить в интерфейсе подписи «30 кю … 5 дан» на «разряд ЕВСК (ориентир) / описательное название», показать механику выбранного уровня и зафиксировать принцип в решениях.

**Architecture:** `Nardy.Core.DifficultyLevel` получает `SportsRank`, `Title`, `DisplayLabel`, `MechanismText`; `Nardy.App` (`LevelChooser`, `MainViewModel`) выводит их в UI; `GamePanel.axaml` и меню в `GameScreen.axaml` показывают механику и примечание об ориентире. `Nardy.AI`, `Nardy.AI.Onnx` не меняются, новых пакетов нет.

**Tech Stack:** .NET 8, C# 12, Avalonia 11.3, xUnit 2.9.

**Spec:** `docs/superpowers/specs/14-level-labels-spec.md`

## Global Constraints

- `backend.md` §2: `DifficultyLevel` — `Enumeration`, публичных полей нет.
- `backend.md` §5: XML-доки на русском у каждого публичного члена (CS1591 — ошибка).
- `AGENTS.md` §6: биндинги только с `x:DataType`; вид не хранит логику и состояние игры.
- `AGENTS.md` §9: имена тестов на русском; один тест — одно утверждение (кроме проверки состояния).
- Кю/дан в UI не показываются; `RankLabel` остаётся внутренней нотацией и в сообщении `AiFactory` (тест `AiFactoryTests` не меняется).
- Все сборки и тесты — с `-m:1`.

## Review Focus

- Уровень без готовой модели: подсказка называет новый формат («КМС / Сильный любитель»), нейроуровни скрыты.
- Смена уровня: `LevelMechanismText` и `OpponentInfoText` обновляются; `settings.json` хранит `Name`, а не подпись, — сохранённый выбор не ломается.
- Длинные нарды: подсказка не упоминает `short.onnx`; в списке 5 подписей «… / …».
- Недоступный уровень из настроек: сброс на «I разряд / Любитель» (10 кю, `Name = Intermediate`).
- `AiFactory` без модели: сообщение по-прежнему содержит «5 кю» (внутренняя `RankLabel`).

---

### Task 1: DifficultyLevel — разряд, описание, механика

**Recommended Skill:** `superpowers:test-driven-development`

**Files:**
- Modify: `src/Nardy.Core/Common/DifficultyLevel.cs`
- Test: `tests/Nardy.Tests/Common/DifficultyLevelTests.cs`

**Interfaces:**
- Produces: `string SportsRank { get; }`, `string Title { get; }`, `string DisplayLabel { get; }`, `string MechanismText { get; }` у `DifficultyLevel`.

- [x] **Step 1:** добавить в `DifficultyLevelTests` failing-тесты:
  - `Подпись_уровня_содержит_разряд_и_описание_через_слэш`: `Assert.Equal("III разряд / Начинающий", DifficultyLevel.Beginner.DisplayLabel);`
  - `Новичок_без_разряда`: `Assert.Equal("Без разряда / Новичок", DifficultyLevel.Novice.DisplayLabel);`
  - `Все_уровни_имеют_разряд_и_описание`: 0 уровней с пустыми `SportsRank`/`Title` или без `" / "` в `DisplayLabel`.
  - `Нейроуровни_относятся_к_разряду_КМС`: все `NeuralNetworkRequired` имеют `SportsRank == "КМС"`.
  - `Разряды_по_силе_идут_от_без_разряда_до_КМС`: `OrderByDescending(RankKyu).Select(SportsRank)` равен `["Без разряда","Без разряда","III разряд","II разряд","I разряд","КМС","КМС","КМС","КМС"]`.
  - `Механика_нейро_уровня_называет_глубину_и_оценки`: `DifficultyLevel.Expert.MechanismText == "нейро-MCTS: глубина 2, 150 оценок сети на ход."`
  - `Механика_MCTS_называет_бюджет`: `DifficultyLevel.Intermediate.MechanismText == "MCTS: 800 симуляций на ход."`
  - `Механика_новичка_говорит_о_случайных_ходах`: `DifficultyLevel.Novice.MechanismText == "Случайные ходы: ход выбирается наугад."`
- [x] **Step 2:** `dotnet test tests/Nardy.Tests --no-restore -m:1 --filter DifficultyLevelTests` — красный (свойств ещё нет).
- [x] **Step 3:** реализовать в `DifficultyLevel` приватный конструктор с `sportsRank` и `title`, значения по таблице спеки (Novice/Learner — «Без разряда»; Beginner — «III разряд»; Improver — «II разряд»; Intermediate — «I разряд»; нейроуровни — «КМС»), `DisplayLabel => $"{SportsRank} / {Title}"`, `MechanismText` по формуле (нейро: `нейро-MCTS: глубина {SearchDepth}, {PlayoutBudget} оценок сети на ход.`; MCTS: `MCTS: {PlayoutBudget} симуляций на ход.`; 100 % случайных: `Случайные ходы: ход выбирается наугад.`; иначе `Эвристика + {RandomnessPercent} % случайных ходов.`). Обновить XML-док `RankLabel` («внутренняя нотация, в списке — DisplayLabel»).
- [x] **Step 4:** тот же тест — зелёный.
- [x] **Step 5:** `git add src/Nardy.Core/Common/DifficultyLevel.cs tests/Nardy.Tests/Common/DifficultyLevelTests.cs && git commit -m "feat(core): подписи уровней — разряд ЕВСК (ориентир) / описание, механика"`.

### Task 2: App — подписи, механика, пояснения

**Recommended Skill:** `superpowers:test-driven-development`

**Files:**
- Modify: `src/Nardy.App/Services/LevelOption.cs`, `src/Nardy.App/Services/LevelChooser.cs`, `src/Nardy.App/ViewModels/MainViewModel.cs`, `src/Nardy.App/Views/GamePanel.axaml`, `src/Nardy.App/Views/GameScreen.axaml`, `src/Nardy.App.Desktop/Diagnostics/SmokeCheck.cs`
- Test: `tests/Nardy.App.Tests/LevelChooserTests.cs`, `LevelChooserHintTests.cs`, `MainViewModelTests.cs`, `LayoutTests.cs`

**Interfaces:**
- Consumes: `DifficultyLevel.DisplayLabel`, `DifficultyLevel.SportsRank`, `DifficultyLevel.Title`, `DifficultyLevel.MechanismText` (Task 1).
- Produces: `LevelOption.Label == DifficultyLevel.DisplayLabel`; `MainViewModel.LevelMechanismText`; `MainViewModel.OpponentLevelText == SelectedLevel.Level.SportsRank`; `MainViewModel.OpponentInfoText` содержит `Label` и `MechanismText`; `MainViewModel.ModelStatusText == "Модель wildbg загружена: доступны нейро-уровни (ориентир КМС)."`.

- [x] **Step 1:** обновить/добавить failing-тесты:
  - `LevelChooserTests`: заменить тесты подписей кю/дан на `Подпись_уровня_содержит_разряд_и_описание_через_слэш` (`Novice` → `"Без разряда / Новичок"`) и `Подпись_нейроуровня_содержит_КМС_и_описание` (`Master` → `"КМС / Гроссмейстер"`).
  - `LevelChooserHintTests`: `ExpectedShortHint = "Уровни от «КМС / Сильный любитель» и выше требуют файл models/short-wildbg.onnx в папке models."`; в `Подсказка_называет_самый_слабый_скрытый_уровень` — `weakestHidden.DisplayLabel`.
  - `MainViewModelTests`: в `Сведения_о_сопернике_содержат_уровень_вариант_и_цвет` заменить `"30 кю"` на `"Без разряда / Новичок"`; добавить `Смена_уровня_уведомляет_о_механике` (PropertyChanged содержит `nameof(LevelMechanismText)`).
  - `LayoutTests`: `Панель_показывает_механику_уровня_и_ориентир_разряда` — `GamePanel.axaml` содержит `LevelMechanismText` и «ориентир», `GameScreen.axaml` — `LevelMechanismText`.
- [x] **Step 2:** `dotnet test tests/Nardy.App.Tests --no-restore -m:1` — красный.
- [x] **Step 3:** реализовать:
  - `LevelOption` XML-док: «подпись „разряд / описание“»;
  - `LevelChooser`: `new LevelOption(level, level.DisplayLabel)`; подсказки: Short — `$"Уровни от «{weakestHidden.DisplayLabel}» и выше требуют файл {ShortModelPath} в папке models."`, Long — `$"Уровни от «{weakestHidden.DisplayLabel}» и выше для длинных нард пока недоступны: готовой модели нет."`;
  - `MainViewModel`: `ModelStatusText`, свойство `LevelMechanismText => SelectedLevel.Level.MechanismText` и его уведомление в `SelectedLevel`; `OpponentInfoText = $"Соперник: {SelectedLevel.Label} · {SelectedLevel.Level.MechanismText} · {SelectedVariant.Title} · вы: {ColorTitles[_human]}"`; `OpponentLevelText = SelectedLevel.Level.SportsRank`; XML-док свойства `OpponentLevelText` — «например, „КМС“»;
  - `GamePanel.axaml`: после ComboBox уровня — `<TextBlock Text="{Binding LevelMechanismText}" .../>` и `<TextBlock Text="Разряд — ориентир сложности по шкале ЕВСК, а не официальный спортивный разряд." .../>`;
  - `GameScreen.axaml` (меню): то же после ComboBox уровня;
  - `SmokeCheck.cs`: сообщение «уровень по умолчанию доступен» вместо «10 кю доступен».
- [x] **Step 4:** `dotnet test NardyEngine.sln --no-restore -m:1` — зелёный; `Nardy.App.Desktop --smoke` — `SMOKE: OK`, подписи с ` / `.

### Task 3: Android и фиксация

**Files:** сборка APK; скриншот `artifacts/rank-01-levels.png`; `docs/superpowers/plans/14-level-labels.md`, `DECISIONS.md`, `AGENTS_NARDY.md`, `docs/05-development.md`, `models/README.md`; коммит.

- [x] **Step 1:** `dotnet build src/Nardy.App.Android -c Release -m:1`; установить, открыть «Настройки партии» → скриншот `artifacts/rank-01-levels.png` (в списке «… / …», под списком механика и примечание).
- [x] **Step 2:** `dotnet test NardyEngine.sln --no-restore -m:1`; Desktop `--render`; заполнить «Результат» плана 14.
- [x] **Step 3:** `DECISIONS.md` — D-019; `AGENTS_NARDY.md` §4 — примечание про формат подписи; `docs/05-development.md:22` и `models/README.md` — новые формулировки; коммит `feat(app): подписи уровней «разряд ЕВСК / описание»`; `git log --oneline -3`.

## Результат

**Проверка (17.12.2026).**
- `dotnet build NardyEngine.sln --no-restore -m:1`: 0 предупреждений, 0 ошибок; `dotnet test NardyEngine.sln --no-restore -m:1`: `Nardy.Tests` — 530 пройдено / 6 пропущено, `Nardy.App.Tests` — 215 пройдено / 0.
- Desktop `--smoke`: `SMOKE: OK`; уровни (Короткие нарды): «Без разряда / Новичок, Без разряда / Ученик, III разряд / Начинающий, II разряд / Продвинутый, I разряд / Любитель, КМС / Сильный любитель, КМС / Эксперт, КМС / Мастер, КМС / Гроссмейстер»; длинные — 5 подписей; `--render artifacts/rank-desktop-1280x800.png` — `RENDER: ... (93918 байт, 1100x660)`.
- Android: Release APK `src\Nardy.App.Android\bin\Release\net8.0-android34.0\ru.nardyengine.app-Signed.apk` собран (0/0), установлен на `WKUYD22914002755`. В портрете: список уровней — 9 подписей «… / …» (`artifacts/rank-01-levels.png`); под ComboBox — «нейро-MCTS: глубина 1, 75 оценок сети на ход.», «Разряд — ориентир сложности по шкале ЕВСК, а не официальный спортивный разряд.», «Модель wildbg загружена: доступны нейро-уровни (ориентир КМС).»; в шапке — бейдж «нейро» и «КМС». Автоповорот возвращён (`accelerometer_rotation=1`, `user_rotation=0`).
- Решение: D-019; `AGENTS_NARDY.md` §4, `docs/05-development.md:22`, `models/README.md` обновлены.
- Отклонение от плана: тест `Смена_уровня_уведомляет_о_механике` и `Уровень_показывает_разряд_и_механику` добавлены в `MainViewModelTests` (в плане — один тест); `LayoutTests` проверяет примечание «ориентир сложности по шкале ЕВСК» в `GamePanel.axaml`.
