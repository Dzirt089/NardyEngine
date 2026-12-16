# 07 — Полный независимый аудит NardyEngine

**Статус:** завершён 16.12.2026
**Цель:** проверить, что заявленное в 5 этапах реально есть, собирается, проходит тесты и работает на телефоне; найти дефекты; исправить мелкие; доложить честно.
**Отчёт:** `docs/superpowers/reports/2026-12-16-full-audit.md`

## Часть 0. Подготовка окружения

- [x] 0.1. Проверить `git config user.name` / `user.email` → `suoza` / `suoza089@gmail.com`.
- [x] 0.2. ADB уже был установлен (winget, 37.0.4, dl.google.com), PATH настроен; `adb devices` → `WKUYD22914002755 device`. Переустановка не потребовалась (отступление от буквы задания — основание: работает).
- [x] 0.3. `.gitignore` корректен; `NuGet.Config` — только nuget.org, машинных путей нет; модели wildbg в git; пустой `Текстовый документ.txt` удалён; `ScratchWildbg.cs` и временных файлов нет.
- [x] 0.4. Ветка `main`, `git add .`, первый коммит `f759ea2 chore: initial NardyEngine import (Core, AI, ONNX wildbg, Avalonia, Android head)`, `git status --short` чист.

## Часть 1. План аудита и базовые команды

- [x] 1.1. Создан `docs/superpowers/plans/07-full-audit.md` и отчёт.
- [x] 1.2. SDK 8.0.428 + 10.0.404; workload android 34.0.154; `dotnet build --no-incremental -m:1` — 0 предупреждений / 0 ошибок; `dotnet test` — Nardy.Tests **515 passed / 6 skipped**, Nardy.App.Tests **140 passed** (совпало с заявленным).
- [x] 1.3. Пропущенные тесты выписаны с причинами: 2 `OnnxEvaluatorTests` (нет `models/short.onnx`, контракт 03) и 4 `WildbgStrengthTests` (нужен `NARDY_STRENGTH=1`) — ожидаемо.

## Часть 2. Аудит по слоям

- [x] 2.1. Инфраструктура: sln/global.json/props/CPM/пакеты/запрещённые пакеты/границы — проверены; расхождения: `PROJECT.md` (исправлен), нет `Nardy.Problems`, Android без AI.Onnx, корневой пустой `Directory.Packages.props` (удалён).
- [x] 2.2. Nardy.Core: типы, Board, ShortRules (default strict/App false), правила коротких/длинных, GameState, тесты, grep — OK; поправлен комментарий `Board` `sbyte[32]`.
- [x] 2.3. Nardy.AI: зависимости, порт-оценщики, 7 селекторов, AiFactory, MCTS (playout/24/UCB1/seed), 9 уровней, тесты, grep — OK; пороги матч-тестов ниже заявленных результатов — зафиксировано.
- [x] 2.4. Nardy.AI.Onnx: контракт 03, Wildbg (202/186, 1−win, профили, пара), models SHA-256, тесты, grep — OK; спец. 03 §5 (найденная форма) и пустой путь — низкие расхождения.
- [x] 2.5. Nardy.App/Desktop/Android: проекты, пакеты, композиция, жизненные циклы, GameScreen/MainWindow, MainViewModel, LevelChooser, BoardPainter, SettingsStore, логи, диагностика, тесты, Android — проверены; найдены дефекты: тема AppCompat (исправлен), портретная вёрстка, Android без AI.Onnx/лога, MainWindow без меню/файлов.
- [x] 2.6. Документы/процессы: DECISIONS (15, без пропусков; D-015→D-012), NARDY_RULES, 05-development, PROJECT, specs/plans, check.ps1/sh, ci/release, grep-свип — проверены; исправлены повреждённые строки и устаревшие доки.

## Часть 3. Проверка Desktop

- [x] 3.1. `.\check.ps1 -Restore` → `SMOKE: OK`, `RENDER: ...check.png (93708 байт, 1100x660)`, `ПРОВЕРКА ПРОЙДЕНА`, exit 0.
- [x] 3.2. `--smoke` exit 0; `--render` светлая (93708) и тёмная (97497, `--dark`) — exit 0, PNG 1100x660; доска/кубики-точки/подсветки/палитры видны.
- [x] 3.3. Копия без `models/`: «нейросетевые уровни скрыты», уровни 30–10 кю, `SMOKE: OK`, exit 0.
- [x] 3.4. `dotnet publish -c Release -r win-x64 --self-contained -m:1` → `artifacts\publish-win`; exe `--smoke` → `SMOKE: OK`, exit 0.

## Часть 4. Проверка Android на телефоне

- [x] 4.1. `adb devices` → `WKUYD22914002755 device` (Android 12 / API 31, CTR-LX1).
- [x] 4.2. `dotnet build src\Nardy.App.Android -c Debug -t:Run -m:1` → сборка 0 ошибок.
- [x] 4.3. После исправления темы: запуск, скриншоты (`android-01-launch.png`, `android-02-dice.png`, `android-03-landscape.png`, `android-04-select.png`, `android-05-move.png`), тапы «Бросить кубики» и ход 13→9, поворот туда-обратно — без падений.
- [x] 4.4. До исправления снят logcat (`artifacts/android-launch.logcat.txt`), причина — тема AppCompat; исправлено по TDD (`58bfe9b`), повторный запуск успешен.
- [x] 4.5. Release APK: `ru.nardyengine.app-Signed.apk` — 44 954 105 байт.
- [x] 4.6. Не проверено: API 34 на устройстве (у телефона API 31), Android CI job, iOS/osx/linux RID.

## Часть 5. Сводный отчёт

- [x] 5.1. `docs/superpowers/reports/2026-12-16-full-audit.md` создан.
- [x] 5.2. «Результат» и «Исправления» заполнены.
- [x] 5.3. Исправления — отдельными коммитами (см. ниже), build+test после правок: 0 предупреждений / 0 ошибок, 515+141 passed.
- [x] 5.4. Финальный коммит отчёта/плана; `git log --oneline -5` — в отчёте/ответе.

---

## Исправления

### I-1 (высокий). Android: отсутствует тема AppCompat — ИСПРАВЛЕНО (`58bfe9b`)

- **Симптом:** `FATAL EXCEPTION: main`, `IllegalStateException: You need to use a Theme.AppCompat theme (or descendant) with this activity` в `AvaloniaActivity.onCreate`.
- **Причина:** `MainActivity : AvaloniaMainActivity` → `AppCompatActivity`; тема не задана ни в манифесте, ни в `[Activity]`. `Avalonia.Android 11.3.23` зависит от `Xamarin.AndroidX.AppCompat 1.6.1.5`.
- **TDD:** тест `LifetimeTests.Android_активность_имеет_тему_AppCompat` (красный до правки).
- **Правка:** `Theme = "@style/Theme.AppCompat.NoActionBar"` в `[Activity]` `src/Nardy.App.Android/MainActivity.cs`.
- **Проверка:** тест зелёный; полный `dotnet test` — 515/6 + 141; приложение запускается на телефон, тапы работают.

### I-2 (низкий, doc). Повреждённая строка D-012 — ИСПРАВЛЕНО (`ebd201b`)

`DECISIONS.md:174-175`: восстановлены `release.yml` и тег `v*`; U+000B в файле больше нет.

### I-3 (низкий, doc). Сломанное приложение спецификации 01 — ИСПРАВЛЕНО (`eff219c`)

`docs/superpowers/specs/01-short-core-spec.md:119`: литеральные `` `n `` заменены переносами; заголовок «## Приложение…» восстановлен; inline-код `` `new Random(seed)` `` сохранён.

### I-4 (средний, doc). Устаревшие PROJECT.md и docs/05-development.md — ИСПРАВЛЕНО (`97b8183`)

PROJECT.md: убран неиспользуемый `Microsoft.Extensions.TimeProvider.Testing`, добавлены реальные тестовые пакеты (`xunit 2.9.2`, `Microsoft.NET.Test.Sdk 17.11.1`, `xunit.runner.visualstudio 2.8.2`), модели — «хранятся в git», Android — собирается и запускается, iOS — проекта нет.
docs/05-development.md: модели в git, публикация с `-m:1` проверена, Android-раздел актуализирован.
Осталось: у тестовых пакетов нет D-xxx (зафиксировано в отчёте).

### I-5 (низкий, doc). Комментарий `Board` `sbyte[28]` → `sbyte[32]` — ИСПРАВЛЕНО (`1123b45`)

### I-6 (низкий, doc). Устаревшие ремарки `WildbgModels.cs` — ИСПРАВЛЕНО (`a6e6770`)

### I-7 (низкий). Пустой корневой `Directory.Packages.props` — ИСПРАВЛЕНО (`954c392`)

### I-8 (низкий, doc). `05d-device-run.md` — хвост Task 5 и старый хеш — ИСПРАВЛЕНО в финальном коммите отчёта

### Не исправлено (требует решения владельца / изменение дизайна)

- D-2: Android портрет — доска сжата колонкой 320 dp в `GameScreen.axaml`.
- D-3: Android-голова не подключает `Nardy.AI.Onnx` и файловый лог-провайдер (D-011/backend.md §1).
- D-4: D-xxx для тестовых пакетов.
- D-5: проекта `Nardy.Problems` нет при упоминании в AGENTS/backend.
- D-12/D-13: сообщение о найденной форме и `ArgumentException` на пустой путь в ONNX-загрузчиках.
- D-14/D-16/D-17–D-20: исторические пробелы документации (02-short-ai-heuristics, разделы «Результат»), MainWindow без меню/файлов, пороги матч-тестов ниже заявленных, мелочи.

---

## Результат

Аудит завершён 16.12.2026. Подтверждено: решение собирается без предупреждений (0/0), тесты совпадают с заявленными (515 passed / 6 skipped + 140; после аудита App.Tests 141), Desktop `check.ps1 -Restore` проходит (`SMOKE: OK`, `RENDER: 93708 байт 1100x660`, `ПРОВЕРКА ПРОЙДЕНА`), render светлая/тёмная и `--smoke` без моделей работают, Desktop publish win-x64 self-contained запускается с `SMOKE: OK`. Android: Debug-сборка ставится, после исправления темы AppCompat приложение запускается на устройстве (Android 12/API 31), «Бросить кубики» и ход 13→9 через adb tap работают, поворот туда-обратно без падения, Release APK 44 954 105 байт. Найдено и исправлено 7 мелких/один высокий дефект (отдельными коммитами); не исправлены без решения владельца портретная вёрстка Android, подключение AI.Onnx/лога на Android, Nardy.Problems, D-xxx тестовых пакетов и ряд doc-расхождений. Подробности — `docs/superpowers/reports/2026-12-16-full-audit.md`.
