# 12 — нейросетевые модели на Android (D-3 аудита 07) и дизайн уровней

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`).

**Goal:** подключить `Nardy.AI.Onnx` + ONNX Runtime к Android-голове, вложить модели wildbg ассетом в APK, показать нейроуровни и играть ими на телефоне; оформить подписи/подсказки о модели в UI.

**Architecture:** `Nardy.AI.Onnx` — загрузка из `byte[]` и `OnnxShortModelLoader : IShortModelLoader`; `Nardy.App` — порт `IShortModelLoader`, `EvaluatorCatalog`, `EvaluatorProvider`, подсказка о модели (без ссылки на ONNX); `Nardy.App.Desktop` — `EvaluatorSetup` через порт; `Nardy.App.Android` — ссылка на `Nardy.AI.Onnx`, ассеты `Models/*.onnx`, регистрация провайдера и файлового журнала в `MainActivity`. Core/AI не меняются, новых пакетов нет.

**Spec:** `docs/superpowers/specs/12-android-onnx-spec.md`

## Global Constraints
- Core/AI не трогать; `Nardy.App` не ссылается на `Nardy.AI.Onnx`/ONNX Runtime (архитектурные тесты `ArchitectureTests`).
- Новые пакеты не вводить: используется уже существующий `Microsoft.ML.OnnxRuntime` 1.23.2 (D-006).
- `Result` для ожидаемых отказов (backend.md §3); тексты ошибок на русском; XML-доки на русском (CS1591 — ошибка).
- Время — `TimeProvider`; логи — `[LoggerMessage]` на русском только в головах/App.

---

### Task 1: Nardy.AI.Onnx — загрузка моделей из байтов и реализация порта
**Files:** `src/Nardy.AI.Onnx/WildbgOnnxEvaluator.cs`, `OnnxEvaluator.cs`, `OnnxShortModelLoader.cs` (new); `src/Nardy.App/Services/IShortModelLoader.cs` (new), `EvaluatorCatalog.cs` (new); `tests/Nardy.Tests/OnnxEvaluatorTests.cs` / `WildbgOnnxEvaluatorTests.cs` (новые проверки), `tests/Nardy.App.Tests/EvaluatorCatalogTests.cs` (new).
- [x] **Step 1:** Тесты `Nardy.Tests`: `WildbgOnnxEvaluator.LoadModels(contactBytes, raceBytes)` даёт оценку стартовой позиции 0.460801 (pair) и `LoadModels(contactBytes)` — 0.473254 (единая v0008); пустые байты / битые байты → `Result` с причиной; `OnnxEvaluator.LoadModel(bytes)` на `short-wildbg.onnx` → отказ контракта (198→1) с русской причиной.
- [x] **Step 2:** Реализовать `LoadModels(byte[] contact, byte[]? race)` и `LoadModel(byte[] model)` через `InferenceSession(byte[])` + такую же проверку контракта; файловые `LoadModels(string, string?)`/`LoadModel(string)` читают файл и вызывают байтовую перегрузку (или наоборот — без дублирования проверки).
- [x] **Step 3:** `IShortModelLoader` в `Nardy.App.Services` (`Result<IPositionEvaluator> LoadShort(byte[] contact, byte[]? race, string? legacy)`); `OnnxShortModelLoader` в `Nardy.AI.Onnx` (pair → wildbg, иначе единая → wildbg, иначе legacy → `OnnxEvaluator`). Тесты `EvaluatorCatalogTests`: пара предпочтительнее единой; битая пара → отказ; legacy; пустой набор → пустой провайдер с причиной; `EvaluatorProvider.GetEvaluator(Short)!.IsReady` и `LevelChooser.GetModelHint(Short) == null`.
- [x] **Step 4:** `EvaluatorCatalog` (`Nardy.App.Services`): `Build(IShortModelLoader, byte[] contact, byte[]? race, byte[]? legacy)` → `Result<EvaluatorProvider>`; `ShortModelStatus` (готова/причина); `ModelLoaderLog` (LoggerMessage) для записи в журнал головы.

### Task 2: Desktop через порт
**Files:** `src/Nardy.App.Desktop/EvaluatorSetup.cs`.
- [x] **Step 1:** `FindModelsDirectory` остаётся; загрузка — через `OnnxShortModelLoader` + `EvaluatorCatalog`; `--smoke` с моделями по-прежнему показывает 9 уровней и `SMOKE: OK`; без моделей — 5 уровней.
- [x] **Step 2:** `dotnet test` (Nardy.Tests + App.Tests) зелёные, Desktop build 0/0.

### Task 3: Android — ссылка на ONNX, ассеты, провайдер, файловый журнал
**Files:** `src/Nardy.App.Android/Nardy.App.Android.csproj`, `MainActivity.cs`, `Logging/AndroidLog.cs` + `Logging/FileLoggerProvider.cs` (new, по образцу Desktop), `tests/Nardy.App.Tests/ArchitectureTests.cs`/`LifetimeTests.cs` (проверки).
- [x] **Step 1:** Тесты на исходники: `Nardy.App.Android.csproj` содержит `ProjectReference` на `Nardy.AI.Onnx` и `AndroidAsset` для `short-wildbg-contact.onnx`/`short-wildbg-race.onnx`/`short-wildbg.onnx`; `MainActivity` использует `EvaluatorCatalog`/`OnnxShortModelLoader`, читает `Assets.Open` и регистрирует `IEvaluatorProvider`; `App`-проект по-прежнему без `Nardy.AI.Onnx`.
- [x] **Step 2:** csproj: `ProjectReference` на `Nardy.AI.Onnx`; `AndroidAsset Include="..\..\models\short-wildbg-contact.onnx" Link="Models\short-wildbg-contact.onnx"`, то же для race и `short-wildbg.onnx`.
- [x] **Step 3:** `MainActivity`: `AppComposition.Build(services => { settings; logging AddProvider(FileLoggerProvider); EvaluatorProvider = BuildAndroidEvaluators(Assets, ...) })`; чтение ассетов в `byte[]` с `try/catch` (ошибка → пустой провайдер + лог, приложение не падает). `AndroidLog` — `[LoggerMessage]` на русском.
- [x] **Step 4:** `dotnet build src\Nardy.App.Android -c Release -m:1` — 0 ошибок; проверить содержимое APK: `aapt2 dump resources`/`unzip -l` → `assets/Models/*.onnx`, `lib/arm64-v8a/libonnxruntime.so`.

### Task 4: Дизайн подписей о модели и нейроуровней
**Files:** `src/Nardy.App/Services/LevelChooser.cs`, `ViewModels/MainViewModel.cs`, `Views/GameScreen.axaml` (+ `.cs` при необходимости); тесты `LevelChooserHintTests.cs`/`LayoutTests.cs`.
- [x] **Step 1:** Тесты: при готовом оценщике `ModelHint` — `null`, в списке уровней есть 9 кю / 5 кю / 1 дан / 5 дан; при недоступном — подсказка про `models/short-wildbg.onnx`; в `MainViewModel.OpponentInfoText` для нейроуровня есть пометка «нейро» (например, «Соперник: 5 дан · нейро · Короткие нарды · вы: Белые»). Существующие тесты подписей уровней не ломать.
- [x] **Step 2:** `LevelChooser.GetModelHint`: при готовом оценщике `null`; `MainViewModel.OpponentInfoText` — суффикс « · нейро» для `SelectedLevel.Level.NeuralNetworkRequired`; в `GameScreen` — в шапке/панели бейдж нейроуровня (небольшой `<Border>` с текстом «нейро») при `SelectedLevel.Level.NeuralNetworkRequired`; в меню — строка «Модель wildbg загружена (contact + race)» при готовом оценщике (новое свойство `ModelStatusText`, пустое, если нет модели; при отказе — причина). Новые строки — через свойства модели представления (без логики в виде).
- [x] **Step 3:** `LayoutTests` — наличие бейджа/строки состояния модели; `dotnet test` зелёный.

### Task 5: Проверка на телефоне и фиксация
- [x] **Step 1:** `dotnet build src\Nardy.App.Android -c Release -t:Run -m:1`; открыть меню «Настройки партии» → список уровней (30…10 кю + 9 кю, 5 кю, 1 дан, 5 дан) → скриншот `artifacts/onnx-01-levels.png`; выбрать «9 кю», «Новая партия» → скриншот `onnx-02-neural-thinking.png` (бейдж «нейро», «Соперник думает…»), дождаться хода ИИ → `onnx-03-after-neural-ai.png`; logcat без FATAL; замерить время хода нейро-ИИ.
- [x] **Step 2:** Desktop `--smoke`, `--render`; `dotnet test NardyEngine.sln -m:1` — зелёные.
- [x] **Step 3:** Обновить `docs/superpowers/plans/12-android-onnx.md` («Результат»), `DECISIONS.md` (D-017: модели wildbg ассетом в Android APK, ONNX Runtime в Android-голове через `Nardy.AI.Onnx`, порт `IShortModelLoader`), `PROJECT.md` (пакеты/головы), коммит `feat(android): …`, `git log --oneline -3`.

---

## Результат

**Проверка (17.12.2026).**
- `dotnet test NardyEngine.sln --no-restore -m:1`: `Nardy.Tests` — 522 пройдено / 6 пропущено, `Nardy.App.Tests` — 212 пройдено / 0. Desktop `--smoke`: `SMOKE: OK`; уровни коротких нард: 30 кю, 25 кю, 20 кю, 15 кю, 10 кю, 9 кю, 5 кю, 1 дан, 5 дан.
- Release APK `src\Nardy.App.Android\bin\Release\net8.0-android34.0\ru.nardyengine.app-Signed.apk` (77 383 733 байт после финальной пересборки): внутри `assets/Models/short-wildbg-contact.onnx`, `short-wildbg-race.onnx`, `short-wildbg.onnx` и `lib/arm64-v8a/libonnxruntime.so`; установлен на `WKUYD22914002755` (Android 12, arm64-v8a).
- На телефоне: в списке уровней есть 9 кю, 5 кю, 1 дан, 5 дан (`artifacts/onnx-01-levels.png`, `artifacts/layout-02c-portrait-levels.png`); строка «Модель wildbg загружена: доступны уровни 9 кю – 5 дан.»; бейдж «нейро»; нейро-ИИ (9 кю) сыграл первым ходом 24/20 (4), 24/23 (1) — `artifacts/layout-07-landscape-after-ai.png`; время хода ~5 с (от нажатия «Новая партия» до статуса «Ходят: Чёрные» — 5.3 с вместе с захватом экрана); `logcat` без FATAL.
- Отличие от плана: порт `IShortModelLoader` размещён в `src/Nardy.AI/IShortModelLoader.cs` (а не в `Nardy.App.Services`): `Nardy.App` не может ссылаться на `Nardy.AI.Onnx`, а `Nardy.AI` доступен и App, и AI.Onnx. Реализация — `src/Nardy.AI.Onnx/OnnxShortModelLoader.cs`.
- `AndroidEvaluatorSetup` при отсутствии/битом ассете или сбое ONNX Runtime возвращает пустой `EvaluatorProvider` и пишет `AndroidLog.ModelLoadFailed/RuntimeFailed` — игра остаётся на 30–10 кю.
- Раскладка (портрет/ландшафт) проверена и описана в плане 13; `minSdkVersion` и `SupportedOSPlatformVersion` — 24.
