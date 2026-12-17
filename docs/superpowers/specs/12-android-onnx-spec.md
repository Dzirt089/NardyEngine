# Спецификация 12 — нейросетевые модели на Android (дефект D-3 аудита 07) и дизайн уровней

**Дата:** 17.12.2026
**Основание:** пользователь: «нужен классный дизайн; так реши задачу для андроид — задача (D-3 аудита 07): подключить Nardy.AI.Onnx + ONNX Runtime под Android и положить модель ассетом в APK».

## Что известно
- D-3 (аудит 07, средний): `Nardy.App.Android` не ссылается на `Nardy.AI.Onnx`, не регистрирует оценщик (и файловый лог), поэтому на телефоне нейроуровни (9 кю, 5 кю, 1 дан, 5 дан) всегда скрыты; `AppComposition` регистрирует пустой `EvaluatorProvider`.
- `Nardy.AI.Onnx` использует `Microsoft.ML.OnnxRuntime` 1.23.2; пакет несёт `runtimes/android/native/onnxruntime.aar` (30 МБ, arm64-v8a/armeabi-v7a/x86/x86_64) и `build/net8.0-android31.0/Microsoft.ML.OnnxRuntime.targets` (`AndroidLibrary` при `AndroidApplication=true`) — то есть ONNX Runtime под Android собирается сам, достаточно `ProjectReference` на `Nardy.AI.Onnx` в Android-голове.
- Модели wildbg в репозитории: `models/short-wildbg-contact.onnx` (752 КБ) + `models/short-wildbg-race.onnx` (733 КБ) — пара предпочтительнее единой v0008; `WildbgOnnxEvaluator.LoadFromDirectory` выбирает пару, если обе есть. Модели для длинных нард нет (D-007).
- Desktop: `EvaluatorSetup` (Desktop) ищет `models/` рядом с exe/репозиторием, грузит `WildbgOnnxEvaluator` или легаси `OnnxEvaluator` (`short.onnx`), возвращает `EvaluatorProvider`.
- Устройство: `CTR-LX1`, Android 12 (API 31), `arm64-v8a`, 4 ГБ+ ОЗУ.
- `WildbgOnnxEvaluator` умеет грузить модели только из файлов (`LoadModels(path, path)`), `OnnxEvaluator.LoadModel(path)` — тоже; потока нет.

## Решения

### A. Общий код загрузки оценщиков в `Nardy.App` (без ONNX Runtime в App)
- `Nardy.App` не может ссылаться на `Nardy.AI.Onnx` (архитектурный тест и backend.md §1: `App ← Core, AI`; ONNX Runtime — только в `Nardy.AI.Onnx`). Поэтому в `Nardy.App` добавляется порт `IShortModelLoader`:
  `Result<IPositionEvaluator> LoadShort(byte[] contact, byte[]? race, string? legacy);` — возвращает готовый оценщик или отказ с причиной.
- `Nardy.AI.Onnx` получает два метода загрузки из байтов (без файла):
  `WildbgOnnxEvaluator.LoadModels(byte[] contact, byte[]? race)` и `OnnxEvaluator.LoadModel(byte[] model)` — через `InferenceSession(byte[])` (без временных файлов и прав на диск); файловые методы делегируют чтению файла и тех же проверок контракта.
- `Nardy.AI.Onnx` получает реализацию порта — `OnnxShortModelLoader : IShortModelLoader` (пара contact+race → `WildbgOnnxEvaluator`, иначе единая v0008; или legacy `short.onnx` → `OnnxEvaluator`). Это единственное место, где `Nardy.App` встречается с ONNX: регистрация в head'ах.
- `Nardy.App/Services/EvaluatorCatalog.cs`: чистая логика выбора — `Pick(contact, race, legacy)` и `Build(loader, bytes...)` + `EvaluatorProvider` + `ModelStatus` (текст «Модель загружена …»/«Модель не загружена: причина» для подсказки), `ShortModelFilePresence` (есть ли файлы в наборе). Ошибки — `Result`, без исключений; причина на русском.
- Desktop `EvaluatorSetup` переводится на тот же порт (`OnnxShortModelLoader`), чтобы не дублировать загрузку; поведение `--smoke`/`--render` не меняется (модель из `models/`).

### B. Android-голова: модель ассетом в APK
- `Nardy.App.Android.csproj`: `ProjectReference` на `Nardy.AI.Onnx`; модель-ассеты (`AndroidAsset` → `assets/Models/`): `short-wildbg-contact.onnx`, `short-wildbg-race.onnx` (пара), `short-wildbg.onnx` (резерв — единая сеть; пары достаточно, но чтобы на офлайн-устройстве и при битой паре был резерв, кладём и её; итого ~2,2 МБ). Дублирование — по решению; в `PROJECT.md`/`DECISIONS.md` фиксируется выбор ассетов.
- `MainActivity.CreateAppBuilder`: до `AppComposition.Build` читает ассеты через `Assets.Open("Models/…")` в `byte[]` (один раз, на старте), собирает `IEvaluatorProvider` через `EvaluatorCatalog.Build(new OnnxShortModelLoader(), …)` и регистрирует его синглтоном; регистрирует файловый лог-провайдер Android (D-011: «свой провайдер журнала») — простой `FileLoggerProvider` в `Nardy.App.Android/Logging` по образцу Desktop (путь — `FilesDir/logs/nardy-ГГГГММДД.log`), `[LoggerMessage]`.
- Ошибка загрузки ассета/создания сессии не роняет игру: `EvaluatorProvider` остаётся пустым, приложение работает на 30–10 кю, причина пишется в журнал и в `ModelHint`.
- `LevelChooser`: при готовом оценщике нейроуровни видны (9, 5 кю, 1 дан, 5 дан); для длинных нард — как раньше (подсказки нет модели D-007).

### C. Дизайн (классный вид)
- Экраны уже приведены к единой палитре и компактной раскладке; в этой задаче дизайн-полировка минимальная, но заметная:
  - В шапке/панели — бейдж «Нейро • 5 дан» (или «Соперник: 9 кю · нейро») для нейроуровней и подсказка в меню: «Модель wildbg загружена (contact + race)» вместо жалобы про `models/`; если модель не загрузилась — причина.
  - Иконка/акцент нейроуровня в списке уровней (префикс «◆» в подписи нейроуровней, только при доступном оценщике).
  - Плавное появление/исчезновение шторки меню (лёгкий fade через анимацию Opacity, без новых пакетов) — если просто; иначе без изменений.
- `LevelOption.Label`: у нейроуровней при доступной модели — «9 кю» (как сейчас); пометка ◆ — в `ModelHint`/шапке, не ломать тесты подписей (`LevelChooserTests`).

## Критерии готовности
- `Nardy.AI.Onnx`: загрузка из `byte[]` (contract + race, единая, legacy) даёт ту же оценку, что из файла (тест: эталон 0.473254 / 0.460801 на стартовой позиции); ошибки формы/пустых байтов → `Result` с русской причиной.
- `Nardy.App`: `EvaluatorCatalog` тестами: пара предпочтительнее единой, битая пара → отказ, legacy, пустой набор → пустой провайдер; `EvaluatorProvider.GetEvaluator(Short).IsReady` → `LevelChooser` показывает 9 нейроуровней и не показывает `ModelHint`.
- Android: `dotnet build src\Nardy.App.Android -c Release` → APK содержит `assets/Models/*.onnx` и `libonnxruntime.so` (arm64-v8a); на телефоне: в меню «Настройки партии» список уровней содержит «9 кю, 5 кю, 1 дан, 5 дан», подсказка «Модель wildbg загружена…» (или причина отказа), ход ИИ нейроуровня делает бросок/шаги и не падает; скриншоты `artifacts/onnx-01-levels.png`, `onnx-02-neural-thinking.png`, `onnx-03-after-neural-ai.png`; logcat без FATAL.
- `dotnet test NardyEngine.sln` зелёный (Desktop не регрессировал: `--smoke` с моделями — 9 уровней).
- Core/AI не меняются; `App` не ссылается на ONNX Runtime (архитектурные тесты зелёные); `PROJECT.md`/`DECISIONS.md` — запись D-017.
