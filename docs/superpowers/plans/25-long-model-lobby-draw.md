# Этап 25: модель длинных нард, настройка партии, розыгрыш цвета — план

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (или subagent-driven-development). Шаги — чекбоксы (`- [ ]`).

**Goal:** обучить и подключить модель длинных нард; упростить настройку партии (уровень без варианта/цвета/темы/обучения/последних партий); сделать розыгрыш цвета с баннером и анимацией для коротких и длинных нард с ИИ.

**Architecture:** `Nardy.AI.Onnx` — `LongPositionEncoder` и вариант в `OnnxEvaluator`, модель `models/long.onnx`; `Nardy.App` — `MainViewModel.ColorDraw.cs`, чистка `LobbyView`/`SettingsSheet`, оверлей в `GameScreen`; головы Desktop/Android подключают модель.

**Tech Stack:** C# 12 / .NET 8, Avalonia 11, ONNX Runtime, xUnit; обучение модели — офлайн-скрипт `tools/train-long/` (C#-генератор данных + Python/numpy/onnx).

**Spec:** `docs/superpowers/specs/25-long-model-lobby-draw-spec.md`

## Global Constraints

- `backend.md` §1: слои `Core ← AI ← Problems ← App`; `AI.Onnx` ссылается на Core/AI и ONNX Runtime; App не ссылается на ONNX Runtime.
- Никаких новых NuGet-пакетов; Python-зависимости только для офлайн-обучения, не входят в приложение.
- Тесты xUnit на русском; TDD: сначала падающий тест, потом код; существующие проверки не ослаблять, менять только под изменившиеся требования.
- Время — через `TimeProvider`/`DispatcherTimer` вида; логи только в `App`/головах; публичные API с XML-доками на русском.
- Android-манифест и ассеты обновляются вместе с моделью; модель хранится в git (`models/README.md`).

## Review Focus

- Равенство кубиков в розыгрыше цвета: повтор, оба заново, без дубля в первом ходе.
- Человек выиграл розыгрыш → Белые, ходит первым с обоими числами; проиграл → Чёрные, ИИ (Белые) сразу начинает ход с числами розыгрыша.
- Старые тесты, ожидающие немедленного старта партии после `NewGame()`: фикстура пролистывает розыгрыш сама; ручной режим `autoColorDraw: false` проверяет этапы.
- Длинные нарды без модели: нейроуровни скрыты, подсказка про `models/long.onnx`; с моделью — все 9 уровней; короткие уровни не ломаются при отсутствии длинной модели.
- Настройка партии не показывает выбора варианта/цвета/темы/обучения/последних партий; меню и шторка настроек содержат тему.

---

### Task 1: Длинный кодировщик и загрузка `long.onnx`

**Files:** `src/Nardy.AI.Onnx/LongPositionEncoder.cs`, `OnnxEvaluator.cs`, `OnnxShortModelLoader.cs`, `src/Nardy.AI/IShortModelLoader.cs`, `src/Nardy.App/Services/EvaluatorCatalog.cs`, `LevelChooser.cs`, `EvaluatorSetup.cs` (Desktop), `AndroidEvaluatorSetup.cs`, Android `.csproj`.

- [x] Шаг 1: тесты `OnnxEvaluatorTests`/`EvaluatorCatalogTests`/`LevelChooserTests`: длинный кодировщик использует `LongRules.OwnNumber`, модель Long загружается отдельно, отсутствие long не ломает short, подсказка называет `models/long.onnx`, `LevelChooser` открывает нейроуровни Long при готовом оценщике.
- [x] Шаг 2: падение тестов.
- [x] Шаг 3: `LongPositionEncoder` (198 входов, свои номера через `LongRules.OwnNumber` для ходящего и соперника), `OnnxEvaluator(NardyVariant variant = Short)` + выбор кодировщика, `IShortModelLoader.LoadLong(byte[]?)`, `EvaluatorCatalog.Build(..., byte[]? longModel = null)`, `LevelChooser.LongModelPath`, Desktop/Android загрузка `long.onnx` (Android-ассет в csproj).
- [x] Шаг 4: тесты зелёные; commit.

### Task 2: Обучение `models/long.onnx`

**Files:** `tools/train-long/` (генератор данных на C#, `train_long.py`, README), `models/long.onnx`, `models/README.md`.

- [x] Шаг 1: C#-генератор: партии длинных нард (LongHeuristic/LongMcts), позиции начала хода, `LongPositionEncoder`, метка победы ходящего; CSV/бинарный датасет.
- [x] Шаг 2: `pip install numpy onnx` (вне проекта), скрипт обучает MLP 198→64→32→1 (ReLU/сигмоида), валидация точности, экспорт ONNX `[N,198] → [N,1]`.
- [x] Шаг 3: положить `models/long.onnx`, добавить `ModelFact`-тест загрузки/диапазона/детерминизма, обновить `models/README.md` (источник, SHA-256, размер, методика).
- [x] Шаг 4: тесты зелёные; commit.

### Task 3: Настройка партии, меню, настройки

**Files:** `LobbyView.axaml`, `SettingsSheet.axaml`, `MainViewModel.Home.cs`, `MainViewModel.cs` (SetupSubtitle), `LayoutTests.cs`, `AccessibilityTests.cs`.

- [x] Шаг 1: обновить/написать тесты разметки: в настройке ИИ нет `Variants`-ComboBox, `Colors`, `Themes`, `OpenTutorialCommand`-кнопки и `RecentGamesCard`; уровень, `Играть`, `Продолжить`, `Назад` остаются; в `SettingsSheet` нет выбора варианта/цвета и галочки «Разыгрывать первый ход», тема есть; у «Партии с другом» выбор варианта остаётся.
- [x] Шаг 2: падение тестов.
- [x] Шаг 3: правки XAML и `MainViewModel.Home.cs` (`SetupSubtitle`, `SetupTitle`); убрать блоки из `LobbyView`/`SettingsSheet`; обновить подписи и `SetupSubtitle`.
- [x] Шаг 4: тесты зелёные; commit.

### Task 4: Розыгрыш цвета в модели

**Files:** `src/Nardy.App/ViewModels/MainViewModel.ColorDraw.cs`, `MainViewModel.cs`, `MainViewModel.Opening.cs`, `MainViewModel.Arena.cs`, `tests/Nardy.App.Tests/ColorDrawTests.cs`, `Support/ViewModelFixture.cs`, обновление `OpeningRollTests`/`MainViewModelColorTests`/`ArenaViewModelTests`.

- [x] Шаг 1: тесты `ColorDrawTests`: после `NewGame()` открыт розыгрыш, партия не начата; этапы `OpponentRoll→HumanRoll→Result→закрыт`; при победе человека он Белые и ходит первым числами розыгрыша; при победе соперника человек Чёрные и ИИ сразу думает; равенство перебрасывается; авто-пролистывание в фикстуре.
- [x] Шаг 2: падение тестов.
- [x] Шаг 3: `ColorDraw` state machine, свойства для оверлея, `PrepareGame`/`Start`/`AdvanceColorDraw`, отказ от выбора цвета в ИИ-режиме, сохранение `ForcedHumanColorForTests` и `OpeningDice`, обновление фикстуры и старых тестов.
- [x] Шаг 4: тесты зелёные; commit.

### Task 5: Оверлей и анимация розыгрыша цвета

**Files:** `GameScreen.axaml`, `GameScreen.axaml.cs`, `LayoutTests.cs`, `AccessibilityTests.cs`.

- [x] Шаг 1: тесты разметки: `ColorDrawOverlay`, `IsVisible="{Binding IsColorDrawOpen}"`, `ColorDrawTitle`, карточки кубиков соперника и человека; доступные имена.
- [x] Шаг 2: падение тестов.
- [x] Шаг 3: разметка оверлея и таймер в `GameScreen.axaml.cs`, вызывающий `AdvanceColorDraw()`; короткий интервал при `ReduceMotion`; пульсация кубика во время броска и показ этапов по таймеру (при `ReduceMotion` без пульсации и с коротким интервалом).
- [x] Шаг 4: тесты зелёные; живой прогон Desktop; commit.

### Task 6: Полная проверка и релиз

- [ ] `.\check.ps1` (сборка, тесты, `--smoke`, `--render`), живой Desktop (розыгрыш цвета, уровни длинных нард, настройка партии), сборка Android и проверка на устройстве; `git push origin main` и проверка Release; отчёт с ответами про «ошибки» и «Цену хода».
