# Главное окно и установщик Windows — план реализации

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (или superpowers:subagent-driven-development) — шаги отмечены чекбоксами (`- [ ]`).

**Goal:** приложение открывается на главном экране с выбором «Короткие нарды с ИИ», «Длинные нарды с ИИ», «Обучение нардам», «Партия с другом», «Меню»; партия с другом играется локально на одном устройстве; релиз Windows прикладывает установщик `NardyEngine-Setup-<тег>.exe`.

**Architecture:** слой `App`: `MainViewModel` получает частичное состояние экранов (`Home.cs`) и локальный режим друга (актёр хода, без ИИ); `Views` — `HomeView`, `MenuView`, обновлённые `LobbyView`, `GameScreen`; Inno Setup-скрипт и шаг `release.yml`. Core/AI/Problems/AI.Onnx не меняются.

**Tech Stack:** C# 12 / .NET 8, Avalonia 11 (компилируемые привязки `x:DataType`), xUnit, GitHub Actions, Inno Setup 6.

**Spec:** `docs/superpowers/specs/24-main-screen-installer-spec.md`

## Global Constraints

- `backend.md` §1: `Core ← AI ← Problems ← App`; новые изменения только в `App`, `Desktop`-голове/диагностике, CI и документации.
- `backend.md` §9–10: TDD (сначала падающий тест), не ослаблять существующие проверки; вид не хранит состояние игры; логи только `[LoggerMessage]` в `App`; сообщения интерфейса по-русски; новых NuGet-пакетов нет.
- `AGENTS.md` §5: `sealed`, file-scoped namespace, XML-доки на русском, `IReadOnlyList<T>` для публичных списков, приватные поля `_camelCase`.
- Тесты запускать по проектам: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore --no-build -m:1`.
- Сборка: `dotnet build NardyEngine.sln --no-restore -m:1`.
- Установщик: имя файла `NardyEngine-Setup-<тег>.exe`, Inno Setup только на агенте сборки.

## Review Focus

- Старые тесты модели, создающие `MainViewModel` и сразу вызывающие `NewGame()`/`Roll()`: экран по умолчанию — `Arena`, поведение не должно измениться.
- `PlayCommand` из настройки друга: до нажатия «Играть» ИИ-ходы не запускаются, а после — `IsAiThinking` всегда `false`.
- Победный ход в партии с другом: `ResultTitle` называет цвет победителя, запись в историю против уровня не появляется.
- Ручной бросок в партии с другом: после «Закончить ход» без `AutoRoll` кубики не бросаются сами, а с `AutoRoll` — бросаются для следующего цвета.
- Установщик без моделей: сборка должна падать на проверке журнала `ISCC`, а не выпускать `.exe`, который не находит `models/short-wildbg.onnx`.

---

### Task 1: Главный экран и навигация в модели

**Recommended Skill:** `superpowers:test-driven-development`

**Files:**
- Create: `src/Nardy.App/ViewModels/MainViewModel.Home.cs`
- Modify: `src/Nardy.App/ViewModels/MainViewModel.Arena.cs`, `src/Nardy.App/ViewModels/MainViewModel.cs`
- Test: `tests/Nardy.App.Tests/HomeNavigationTests.cs`

**Interfaces:**
- Produces: `MainViewModel.IsHomeOpen`, `IsMenuOpen`, `IsArenaOpen`, `IsLobbyOpen` (вычисляется), `IsFriendSetup`, `IsAiSetup`, `IsFriendGame`, `IsAiMode`, `SetupTitle`, `SetupSubtitle`, `CanExit`, `OpenHome()`, `OpenMenu()`, команды `OpenShortAiCommand`, `OpenLongAiCommand`, `OpenFriendGameCommand`, `OpenMenuCommand`, `OpenHomeCommand`, `ExitCommand`.

- [ ] **Step 1: Написать падающие тесты навигации**

```csharp
// tests/Nardy.App.Tests/HomeNavigationTests.cs
[Fact] public void Команда_коротких_нард_выбирает_короткий_вариант_и_открывает_настройку()
{
    var viewModel = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble).ViewModel;
    viewModel.OpenShortAiCommand.Execute(null);
    Assert.True(viewModel.IsLobbyOpen && !viewModel.IsHomeOpen && viewModel.IsAiSetup && !viewModel.IsFriendSetup);
    Assert.Equal(NardyVariant.Short, viewModel.SelectedVariant.Variant);
    Assert.Equal("Короткие нарды с ИИ", viewModel.SetupTitle);
}
```
Аналогично: `Команда_длинных_нард_...` (Long, «Длинные нарды с ИИ»), `Команда_партии_с_другом_открывает_настройку_без_ИИ` (`IsFriendSetup`, `SetupTitle == "Партия с другом"`, подзаголовок содержит «одном устройстве»), `Команда_меню_открывает_меню`, `Команда_главной_возвращает_на_главный_экран`, `Партия_с_другом_запоминает_режим_после_игры` (`PlayCommand` → `IsFriendGame && IsArenaOpen && !IsAiMode`), `Игра_с_ИИ_запоминает_режим_после_игры` (`!IsFriendGame && IsAiMode`), `Обучение_с_главного_экрана_открывает_шаги` (`OpenHome(); OpenTutorialCommand.Execute(null)` → `IsTutorialOpen && IsHomeOpen`), `Выход_недоступен_без_настольного_приложения` (`Assert.False(viewModel.CanExit)`).

- [ ] **Step 2: Запустить тесты и увидеть отказ компиляции/проверок**

Run: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter FullyQualifiedName~HomeNavigationTests`
Expected: FAIL — у `MainViewModel` нет перечисленных членов.

- [ ] **Step 3: Реализовать `MainViewModel.Home.cs` и перенести состояние экранов**

`AppScreen { Arena, Home, Lobby, Menu }`, поле `_screen = AppScreen.Arena`, `_lobbyFriendMode`, `_gameFriendMode`, `_turnActor` (для задачи 2). `SetScreen` поднимает `IsHomeOpen`/`IsArenaOpen`/`IsLobbyOpen`/`IsMenuOpen`, `RefreshArena()`, `ContinueCommand`/`PrimaryActionCommand` CanExecute. `OpenLobby()` в `Arena.cs` становится `SetScreen(AppScreen.Lobby)`; `IsLobbyOpen => _screen == AppScreen.Lobby`; `Play()` ставит `_gameFriendMode = _lobbyFriendMode`, `_arenaStarted = true`, экран `Arena`, затем `NewGame()`; `Continue()` ставит `Arena` и `Start()`. `Start()` в `MainViewModel.cs` проверяет `!IsArenaOpen` вместо `IsLobbyOpen`. `SetupTitle`/`SetupSubtitle` обновляются при смене `SelectedVariant` и `RefreshLobbyMode()`. `Exit()` вызывает `IClassicDesktopStyleApplicationLifetime.Shutdown()` только при наличии. `CanExit => Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime`.

- [ ] **Step 4: Запустить тесты**

Run: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter FullyQualifiedName~HomeNavigationTests`
Expected: PASS. Затем прогнать `ArenaViewModelTests` (должны остаться зелёными).

- [ ] **Step 5: Commit**

```bash
git add src/Nardy.App/ViewModels tests/Nardy.App.Tests/HomeNavigationTests.cs
git commit -m "feat(app): состояние экранов и команды главного окна"
```

---

### Task 2: Партия с другом (hot-seat) в модели

**Recommended Skill:** `superpowers:test-driven-development`

**Files:**
- Modify: `src/Nardy.App/ViewModels/MainViewModel.cs`, `MainViewModel.Arena.cs`, `MainViewModel.Opening.cs`, `MainViewModel.Turn.cs`, `MainViewModel.Feel.cs`, `MainViewModel.MoveLog.cs`, `MainViewModel.Progress.cs`, `MainViewModel.Mentor.cs`, `MainViewModel.Home.cs`
- Test: `tests/Nardy.App.Tests/FriendGameTests.cs`

**Interfaces:**
- Consumes: `IsFriendGame`, `IsAiMode` из Task 1; `OpenFriendGameCommand`, `PlayCommand`.
- Produces: `TurnStart(..., PlayerColor Actor)`, `_turnActor`, `StartFriendTurn()`, `FriendHintText()`, `FirstPlayerLegend`, `SecondPlayerLegend`.

- [ ] **Step 1: Написать падающие тесты партии с другом**

```csharp
private static ViewModelFixture Fixture(ISettingsStore? settings = null, IGameHistoryStore? history = null)
{
    var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, settings: settings, history: history);
    fixture.ViewModel.OpenFriendGameCommand.Execute(null);
    fixture.ViewModel.PlayCommand.Execute(null);
    return fixture;
}
```
Тесты:
- `Партия_с_другом_начинается_без_ИИ`: `IsFriendGame`, `!IsAiMode`, `!IsAiThinking`, `CanRoll`, `HumanPlateTitle == "Белые"`, `OpponentPlateTitle == "Чёрные"`, `HumanPlayer == PlayerColor.White`.
- `Первый_ход_делают_Белые_и_подсказка_называет_цвет`: после `Roll()` `TurnHintText == "Ходят белые: выберите шашку"`.
- `Ход_Белых_передаёт_очередь_Чёрным_по_закончить_ход`: цикл легальных ходов Белых → `CanEndTurn`, `TurnHintText == "Ход сделан: «Закончить ход» или «Отмена хода»"`, `IsHumanTurnActive==false`, `IsOpponentTurnActive==true`; `EndTurn()` → `CurrentPlayer == Black`, `CanRoll`, `TurnHintText == "Ходят чёрные: бросьте кубики"`; `Roll()` → «Ходят чёрные: выберите шашку», `PlayMove(legal[0])` успешен и меняет доску.
- `Пока_ход_не_подтверждён_ходить_нельзя`: после исчерпания кубиков Белыми `PlayMove(любой легальный)` возвращает отказ.
- `Автобросок_сам_бросает_кубики_следующему_игроку`: фабрика настроек `ManualRoll=false, SkipOpeningRoll=true, TutorialSeen=true`; после `Play` кубики Белых уже брошены; сыграть ход, `EndTurn()` → `Game.CurrentPlayer == Black`, `Game.Dice != null`, `TurnHintText == "Ходят чёрные: выберите шашку"`.
- `Пропуск_хода_сразу_передаёт_очередь`: `LoadPosition(BlockedPosition, White, Dice.Of(1,2))` с позицией, где у Белых нет ходов, `Pass()` → `CurrentPlayer == Black`, `!CanEndTurn`.
- `Отмена_хода_возвращает_кубики_того_же_игрока`: `Roll()`, `PlayMove(legal[0])`, `Undo()` → доска как после броска, `CurrentPlayer == White`, `Game.Dice == dice`, `CanUndo == false`.
- `Розыгрыш_первого_хода_в_партии_с_другом_не_запускает_ИИ`: настройки `ManualRoll=false, SkipOpeningRoll=false`; после `Play` `OpeningDice != null`, `!IsAiThinking`, `Game.Dice != null`, `TurnHintText` содержит «Ходят».
- `Партия_с_другом_не_даёт_подсказку`: после `Roll()` `CanHint == false`.
- `Победа_в_партии_с_другом_называет_цвет`: `LoadPosition(LastCheckerPosition, White, Dice.Of(1,2))`, победный ход → `IsGameOver`, `ResultTitle == "Победа белых"`, `ResultDetails` содержит «Белые» и «Чёрные»; `history.Load()` пуст.
- `Партия_с_другом_не_пишется_в_историю_уровня`: тот же сценарий с `MemoryGameHistoryStore`, `Assert.Empty(history.Load())`.
- `Статистика_кубиков_называет_Белых_и_Чёрных`: `StatsDiceText` содержит «Белые» и «Чёрные», `DiceLuckText` содержит «Белые выбросили».

- [ ] **Step 2: Запустить тесты и увидеть падение**

Run: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter FullyQualifiedName~FriendGameTests`
Expected: FAIL — режим друга не реализован.

- [ ] **Step 3: Реализовать режим друга**

- `PrepareGame()`: при `_gameFriendMode` — `_human = White`, `_ai = Black`, `_selector = null`, статус `«Ходят белые: бросьте кубики.»` (или `OpeningPendingText`), лог `GameStarted(..., "Партия с другом", ...)`; иначе прежняя ветка с `AiFactory.Create`.
- `IsHumanTurn => IsFriendGame ? !IsGameOver && !_awaitingEndTurn : _game.CurrentPlayer == _human`; `CanRoll` допускает `IsFriendGame || _selector is not null`.
- `_turnActor` ставится в `StartFriendTurn()`, `Roll()` (из `_game.CurrentPlayer`), `PlayOpening()` (победитель розыгрыша), `Undo()` (`start.Actor`), `LoadPosition` (`mover`).
- `BeginHumanTurn(Dice)`: актёр — `IsFriendGame ? _turnActor : _human`; `TurnStart` получает `Actor`; `CountRoll(actor, dice)`; в режиме друга `CountRoll` раскладывает по цвету (`White → _humanDice`, `Black → _opponentDice`), в ИИ — по `_human`.
- `PlaySteps`: актёр захватывается один раз; шаги помечают/считают актёра; при `IsFriendGame && _game.CurrentPlayer != actor`: если `passed` — `AppendHumanMoveLog()`, `StartFriendTurn()`, иначе `_awaitingEndTurn = true`; остальные ветки ИИ без изменений; `AppendHumanMoveLog` пишет цвет `IsFriendGame ? _turnActor : _human`.
- `EndTurn()`: для друга без `ReviewTurn`, затем `StartFriendTurn()`; `StartFriendTurn()` ставит `_turnActor = _game.CurrentPlayer`, `_awaitingEndTurn=false`, `ClearSelection()`, `_turnStart=null`, при `_autoRoll` — `Roll()`, иначе статус «Ходят <цвет>: бросьте кубики.» и `Refresh()`.
- `Start()`: при `IsFriendGame` — либо `PlayOpening()`, либо `StartFriendTurn()`; `StartAiTurn` при friend не вызывается.
- `PlayOpening()`: для друга победитель розыгрыша начинает ход человеком: `_turnActor = first`, `Roll(dice)`, `BeginHumanTurn(dice)`, статус `«Розыгрыш первого хода: у Белых N, у Чёрных M — первыми ходят <цвет>.» + ...`.
- `Undo()`: `new GameState(_game.Rules, start.Board, start.Actor)`, `_previousBarOpponent = start.Board.BarCount(start.Actor.Opponent())`, `_turnActor = start.Actor`.
- `Arena.cs`: `IsFriendGame => _gameFriendMode`; `IsAiMode => !_gameFriendMode`; `HumanPlateTitle`/`OpponentPlateTitle` — «Белые»/«Чёрные» для друга; `HumanPipText`/`OpponentPipText` по цвету плашки; `IsHumanWhite` в друге — `true`; активные плашки по цвету `_awaitingEndTurn ? _turnActor : _game.CurrentPlayer`; `FirstPlayerLegend`/`SecondPlayerLegend`; `RefreshArena` уведомляет новые свойства.
- `Turn.cs`: `TurnHintText` — при `IsFriendGame` `FriendHintText()` с цветом; `IsTurnHintAccent` — в друге `!IsGameOver`; `ResultTitle` — «Победа белых/чёрных»; `ResultDetails` — по Белым/Чёрным; `StatsDiceText`/`DiceLuckText` — подписи цветов; `CountRoll` учитывает режим.
- `MainViewModel.cs`: `RefreshStatistics` — `OpponentInfoText` и `OpponentLevelText` для друга; `IsNeuralOpponent` — `!IsFriendGame && ...`; `SelectedRoutes` — актёр; `MarkLastMove/CountStep` в `PlaySteps` — актёр; `BuildSnapshot` — `IsHumanWhite` через свойство/цвет.
- `MoveLog.cs`: `AppendHumanMoveLog` — цвет актёра.
- `Progress.cs`: `RecordGame` — для друга ставит `_gameRecorded = true` и выходит; `DiceLuckText` — подписи цветов.
- `Feel.cs`: `OpponentArrows` — в друге стрелки последнего хода; `RefreshFeedback` — победа в друге даёт `FeedbackCue.Victory`.
- `Mentor.cs`: `CanHint` уже требует `_selector`, друг недоступен; `ShowHint`/`ReviewTurn` не вызываются.

- [ ] **Step 4: Запустить тесты**

Run: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter FullyQualifiedName~FriendGameTests`
Expected: PASS. Затем `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter "FullyQualifiedName!~FriendGameTests"` — прежние тесты зелёные (кроме разметки, её обновление в задаче 3).

- [ ] **Step 5: Commit**

```bash
git add src/Nardy.App/ViewModels tests/Nardy.App.Tests/FriendGameTests.cs
git commit -m "feat(app): локальная партия с другом (hot-seat)"
```

---

### Task 3: Виды главного экрана, меню, настройки, оболочки

**Recommended Skill:** `superpowers:test-driven-development`

**Files:**
- Create: `src/Nardy.App/Views/HomeView.axaml`, `HomeView.axaml.cs`, `MenuView.axaml`, `MenuView.axaml.cs`
- Modify: `src/Nardy.App/Views/LobbyView.axaml`, `GameScreen.axaml`, `GameScreen.axaml.cs`, `SettingsSheet.axaml`, `src/Nardy.App/NardyApplication.axaml.cs`
- Test: `tests/Nardy.App.Tests/LayoutTests.cs`, `AccessibilityTests.cs`

**Interfaces:**
- Consumes: команды и свойства из Task 1–2.
- Produces: разметка `HomeView`, `MenuView`, обновлённые `LobbyView`/`GameScreen`.

- [ ] **Step 1: Написать/обновить тесты разметки и доступности**

- `AccessibilityTests.Screens` += `src/Nardy.App/Views/HomeView.axaml`, `src/Nardy.App/Views/MenuView.axaml`.
- `LayoutTests`:
  - `Главный_экран_настройка_арена_и_меню_переключаются_по_модели`: GameScreen содержит `<local:HomeView`, `IsVisible="{Binding IsHomeOpen}"`, `<local:LobbyView`, `IsVisible="{Binding IsLobbyOpen}"`, `x:Name="Arena"`, `IsVisible="{Binding IsArenaOpen}"`, `<local:MenuView`, `IsVisible="{Binding IsMenuOpen}"`.
  - `Главный_экран_предлагает_пять_пунктов`: HomeView содержит «Короткие нарды с ИИ», «Длинные нарды с ИИ», «Обучение нардам», «Партия с другом», «Меню», команды `OpenShortAiCommand`, `OpenLongAiCommand`, `OpenTutorialCommand`, `OpenFriendGameCommand`, `OpenMenuCommand`, и 5 `AutomationProperties.Name`.
  - `Меню_показывает_настройки_версию_и_выход`: MenuView содержит `<local:SettingsSheet`, `VersionText`, `ExitCommand`, `OpenHomeCommand`, «О программе».
  - `Настройка_партии_различает_ИИ_и_друга`: LobbyView содержит `SetupTitle`, `SetupSubtitle`, `IsAiSetup`, `IsFriendSetup`, `OpenHomeCommand`.
  - `Арена_ведёт_на_главную_иконкой`: GameScreen — `Command="{Binding OpenHomeCommand}"`, `AutomationProperties.Name="На главную"` (вместо «В лобби»).
  - `Карточка_итога_предлагает_новую_партию_и_главную`: `OpenHomeCommand` в ResultCard.
  - `Приложение_при_запуске_открывает_главный_экран`: `NardyApplication.axaml.cs` содержит `viewModel.OpenHome();`.
  - `Настройки_в_меню_не_запускают_партию_скрытно`: SettingsSheet содержит `IsVisible="{Binding IsArenaOpen}"` у кнопки «Новая партия».

- [ ] **Step 2: Запустить и увидеть падение**

Run: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter "FullyQualifiedName~LayoutTests|FullyQualifiedName~AccessibilityTests"`
Expected: FAIL — новых видов и привязок нет.

- [ ] **Step 3: Реализовать виды**

- `HomeView.axaml`: стили `home-title`, `home-subtitle`, `Button.home-card` (+ `.primary`, hover/pressed), `Border.home-card-icon` (52/40), `TextBlock.home-card-title/caption`, `Button.home-menu`, `Border.home-menu-icon`; `ScrollViewer` → `StackPanel MaxWidth="640" Margin="20" Spacing="12"`; четыре карточки режимов и карточка меню с `Command` и `AutomationProperties.Name`; основная карточка — локальные цвета текста `AppAccentTextBrush`; `HomeView.axaml.cs` только `AvaloniaXamlLoader.Load(this)`.
- `MenuView.axaml`: заголовок «Меню», кнопка «Назад» (`OpenHomeCommand`, `AutomationProperties.Name="Назад"`), `<local:SettingsSheet />`, карточка «О программе» (`VersionText`, MIT, `THIRD-PARTY-NOTICES.md`), кнопка «Выход» (`ExitCommand`, `IsVisible="{Binding CanExit}"`, `Content="Выход"`); `MenuView.axaml.cs` — загрузчик разметки.
- `LobbyView.axaml`: заголовок `SetupTitle`, подзаголовок `SetupSubtitle`, кнопка «Назад» (`OpenHomeCommand`); блок «Партия» и уровень/разряд/подсказки модели — `IsVisible="{Binding IsAiSetup}"`; пояснение для друга `IsVisible="{Binding IsFriendSetup}"`; цвет — `IsVisible="{Binding IsAiSetup}"`; тема — всегда; остальные кнопки как раньше; сохранить все токены из старых тестов лобби (`Variants`, `Levels`, `LevelMechanismText`, `ориентир сложности по шкале ЕВСК`, `ModelStatusText`, `ModelHint`, `IsNeuralOpponent`, `Colors`, `Themes`, `PlayCommand`, `ContinueCommand`, `CanContinue`, `Classes="action primary hero"`).
- `GameScreen.axaml`: `<local:HomeView IsVisible="{Binding IsHomeOpen}" />`, `<local:LobbyView IsVisible="{Binding IsLobbyOpen}" />`, `<local:MenuView IsVisible="{Binding IsMenuOpen}" />`, арена `IsVisible="{Binding IsArenaOpen}"`; `LobbyButton` → `Command="{Binding OpenHomeCommand}"`, `AutomationProperties.Name="На главную"`; в плашке соперника бейджи уровня/нейро обернуть в блок с `IsVisible="{Binding IsAiMode}"`; легенда графика — `FirstPlayerLegend`/`SecondPlayerLegend`; кнопка карточки итога «На главную» с `OpenHomeCommand`; в плашках оставить токены `OpponentLevelText`, `IsNeuralOpponent`.
- `GameScreen.axaml.cs`: в `OnKeyDown` вместо `viewModel.IsLobbyOpen` — `!viewModel.IsArenaOpen`.
- `SettingsSheet.axaml`: у `SheetNewGameButton` и пояснения к нему добавить `IsVisible="{Binding IsArenaOpen}"`.
- `NardyApplication.axaml.cs`: `viewModel.OpenHome();` и обновить комментарий.

- [ ] **Step 4: Запустить тесты разметки/доступности и полный набор App-тестов**

Run: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter "FullyQualifiedName~LayoutTests|FullyQualifiedName~AccessibilityTests"`
Expected: PASS. Затем `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1` — всё зелёное.

- [ ] **Step 5: Commit**

```bash
git add src/Nardy.App/Views src/Nardy.App/NardyApplication.axaml.cs tests/Nardy.App.Tests/LayoutTests.cs tests/Nardy.App.Tests/AccessibilityTests.cs
git commit -m "feat(app): главный экран, меню и обновлённые лобби и оболочка"
```

---

### Task 4: Установщик Windows и релизный workflow

**Recommended Skill:** `superpowers:test-driven-development`

**Files:**
- Create: `installer/nardy.iss`
- Modify: `.github/workflows/release.yml`, `.gitignore`, `README.md`, `docs/05-development.md`, `DECISIONS.md`
- Test: `tests/Nardy.App.Tests/ProductionTests.cs`

**Interfaces:**
- Produces: `installer/nardy.iss`, шаг «Установщик (Windows)» в `release.yml`, `dist/NardyEngine-Setup-<тег>.exe` в артефакте `desktop-win-x64`.

- [ ] **Step 1: Написать падающие тесты установщика**

```csharp
[Fact]
public void Релизный_workflow_собирает_установщик_Windows()
{
    var workflow = RepoFile(".github/workflows/release.yml");
    Assert.All(
        new[] { "installer/nardy.iss", "ISCC.exe", "dist/*.exe", "NardyEngine-Setup" },
        token => Assert.Contains(token, workflow));
}

[Fact]
public void Установщик_описывает_приложение_и_модели()
{
    var script = RepoFile("installer/nardy.iss");
    Assert.All(
        new[]
        {
            "[Setup]", "[Files]", "MyAppExeName \"Nardy.App.Desktop.exe\"", "SourceDir", "ModelsDir",
            "OutputBaseFilename=NardyEngine-Setup{#MySuffix}", "SetupIconFile=..\\src\\Nardy.App\\Assets\\nardy.ico",
            "Compression=lzma2/max", "PrivilegesRequired=lowest", "AppId={{", "{#ModelsDir}\\*.onnx", "{app}\\models",
        },
        token => Assert.Contains(token, script));
}
```

- [ ] **Step 2: Запустить и увидеть падение**

Run: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter FullyQualifiedName~ProductionTests`
Expected: FAIL — файла `installer/nardy.iss` и шага workflow нет.

- [ ] **Step 3: Реализовать**

- `installer/nardy.iss`: `#ifndef MyVersion/MySuffix/SourceDir/ModelsDir` с умолчаниями (`0.2.0`, пусто, `..\publish\win-x64`, `..\publish\win-x64\models`); `MyAppName "Nardy Engine"`, `MyAppExeName "Nardy.App.Desktop.exe"`, `AppId={{3A8E0C62-7B4F-4D9E-A1C5-2F6D9E8B7C43}`, `DefaultDirName={autopf}\{#MyAppName}`, `DisableProgramGroupPage=yes`, `OutputDir=..\dist-installer`, `OutputBaseFilename=NardyEngine-Setup{#MySuffix}`, `SetupIconFile=..\src\Nardy.App\Assets\nardy.ico`, `UninstallDisplayIcon={app}\{#MyAppExeName}`, `Compression=lzma2/max`, `SolidCompression=yes`, `PrivilegesRequired=lowest`, `PrivilegesRequiredOverridesAllowed=dialog`, `WizardStyle=modern`, `ArchitecturesAllowed=x64`, `ArchitecturesInstallIn64BitMode=x64`; `[Languages]` russian + english; `[Tasks]` desktopicon unchecked; `[Files]` `{SourceDir}\*` рекурсивно и `{ModelsDir}\*.onnx` в `{app}\models`; `[Icons]` группа + рабочий стол по задаче; `[Run]` запуск после установки.
- `.github/workflows/release.yml`: после шага «Проверка --smoke» добавить шаг «Установщик (Windows)» с `if: matrix.rid == 'win-x64'`, `shell: pwsh`: `choco install innosetup -y --no-progress`, поиск `ISCC.exe`, вызов с `/DMyVersion=${{ needs.version.outputs.version }}`, `/DMySuffix=-${{ needs.version.outputs.tag }}`, `/DSourceDir=$PWD/publish/win-x64`, `/DModelsDir=$PWD/publish/win-x64/models`, `Tee-Object installer-build.log`, проверка `$LASTEXITCODE`, поиск `dist-installer/NardyEngine-Setup*.exe`, проверка журнала по `Nardy\.App\.Desktop\.exe` и `short-wildbg\.onnx`, `short-wildbg-contact\.onnx`, `short-wildbg-race\.onnx`, перенос в `dist/NardyEngine-Setup-$suffix.exe`. В `upload-artifact` добавить `dist/*.exe`.
- `.gitignore`: `dist-installer/`.
- `README.md`: в разделе релизов — установщик Windows `.exe` (прикладывается к релизу); в «Сборке» — как собрать установщик локально (Inno Setup 6, `ISCC /D... installer\nardy.iss`).
- `docs/05-development.md`: короткий раздел «Установщик Windows (этап 24)» с командой сборки и проверкой.
- `DECISIONS.md`: D-031 с решением и последствиями.

- [ ] **Step 4: Запустить тесты**

Run: `dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj --no-restore -m:1 --filter FullyQualifiedName~ProductionTests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add installer/nardy.iss .github/workflows/release.yml .gitignore README.md docs/05-development.md DECISIONS.md tests/Nardy.App.Tests/ProductionTests.cs
git commit -m "feat(release): установщик Windows (Inno Setup) в релизе"
```

---

### Task 5: Полная проверка, живой прогон и релиз

**Recommended Skill:** `superpowers:verification-before-completion`

- [ ] **Step 1:** `.\check.ps1` — сборка, тесты по проектам, `--smoke`, `--render`; зафиксировать вывод.
- [ ] **Step 2:** Живой запуск Desktop: главный экран (5 пунктов), короткие/длинные с ИИ (настройка → партия), «Обучение нардам» (оверлей → закрытие возвращает на главный), «Партия с другом» (ход Белых → «Закончить ход» → ход Чёрных → победа/итог), «Меню» (настройки/тема/версия/назад). Закрыть, удалить профили `%APPDATA%\NardyEngine` и `%LOCALAPPDATA%\NardyEngine`.
- [ ] **Step 3:** Сделать коммит документации/итогов и `git push origin main`; дождаться Release workflow; скачать `NardyEngine-Setup-<тег>.exe` из GitHub Release; установить тихо в отдельный каталог, запустить установленный `Nardy.App.Desktop.exe --smoke`, проверить `models/*.onnx` и ярлык/деинсталлятор; удалить установку; отчитаться выводом команд.
