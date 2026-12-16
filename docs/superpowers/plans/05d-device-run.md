# 05d — Запуск Android-головы на реальном устройстве

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Собрать и запустить `src\Nardy.App.Android` (Debug) на подключённом Android-телефоне через ADB, зафиксировать результат (скриншот/лог) и дать отчёт.

**Architecture:** Android-голова составлена из `Nardy.App`, `Nardy.Core`, `Nardy.AI`, `Nardy.Problems` и `Nardy.AI.Onnx`. Запуск идёт через `dotnet build ... -t:Run -m:1` на устройстве из `adb devices`. Все действия локальные: adb, git, Superpowers-навыки; сторонние API не используются.

**Tech Stack:** .NET 8 (`net8.0-android`), Avalonia UI, Android SDK Platform-Tools (ADB), xUnit.

**Spec:** `.github/workflows/ci.yml`, `docs/05-development.md`, `PROJECT.md`.

## Global Constraints

- Сторонние API не подключать — всё локально через adb, git и Superpowers-навыки.
- Не править код до диагностики; после диагностики — согласовать с владельцем (systematic-debugging).
- Правила `AGENTS.md` и `backend.md` приоритетнее навыков Superpowers.
- В git хранятся модели wildbg (`models/*.onnx`, CC0 1.0); `.gitignore` их не исключает.
- Перед словом «готово» — запустить команду и вставить её вывод (verification-before-completion).

## Review Focus

- Если устройство в статусе `unauthorized` — остановиться и попросить подтвердить отладку по USB.
- Если приложение стартует с чёрным экраном или падает — снять `adb logcat`, не править код.
- Если `dotnet build -t:Run` не работает — вставить полный вывод ошибки.

---

### Task 1: Проверить ADB и устройство

**Files:** нет изменений.

- [x] **Step 1: Проверить, что `adb` в PATH и сервер запущен**

Run: `where.exe adb; adb version; adb devices`
Expected: путь к `adb.exe`, версия 37.0.4, устройство со статусом `device`.

Результат (выполнено ранее): `Google.PlatformTools 37.0.4` из winget (Google LLC, dl.google.com);
`WKUYD22914002755	device`.

- [x] **Step 2: Убедиться, что статус устройства — `device`, не `unauthorized`**

Если `unauthorized` — остановиться, попросить пользователя подтвердить отладку по USB.

---

### Task 2: Проверить Git-репозиторий и модели

**Files:** нет изменений (шаг проверочный).

- [x] **Step 1: Проверить `.gitignore` и наличие моделей в репозитории**

Run: `git log --oneline -1; git ls-files models/`
Expected: коммит существует; три ONNX-файла и `models/README.md` в индексе.

Результат (выполнено ранее; хеш после переоформления первого коммита в аудите 07 — `f759ea2`): первичный коммит существует; модели в git; SHA-256 совпали с `models/README.md`.

---

### Task 3: Собрать и запустить Android-голову на телефоне

**Files:**
- Read: `src/Nardy.App.Android/Nardy.App.Android.csproj`, `src/Nardy.App.Android/MainActivity.cs`, `src/Nardy.App.Android/AndroidManifest.xml`
- Create: `artifacts/android-launch.png` (при успешном запуске), `artifacts/android-launch.logcat.txt` (при падении)

**Interfaces:**
- Consumes: устройство `device` из `adb devices`.
- Produces: факт запуска/падения и артефакты для отчёта.

- [x] **Step 1: Проверить dotnet и Android SDK**

Run: `dotnet --version; dotnet --list-sdks; Get-ChildItem Env:ANDROID*`
Expected: .NET SDK доступен; Android SDK найдена (`ANDROID_HOME`/`ANDROID_SDK_ROOT` или стандартный путь).

Результат: .NET SDK 8.0.428; workload android 34.0.154; Android SDK — `C:\Program Files (x86)\Android\android-sdk`
(android-34, build-tools 34.0.0); `ANDROID_HOME` не задан — передавался в процессе сборки.

- [x] **Step 2: Собрать и запустить на устройстве**

Run: `dotnet build src\Nardy.App.Android -c Debug -t:Run -m:1`
Expected: сборка проходит, APK устанавливается, приложение стартует на телефоне.

Результат: сборка успешна (0 ошибок, 3 предупреждения JAVAC, 1:06); APK установлен
(`ru.nardyengine.app`), но приложение падает при старте — см. Step 4.

- [x] **Step 3: Если приложение стартует — снять скриншот**

Run: `adb exec-out screencap -p > artifacts\android-launch.png`
Expected: файл PNG создан; описать, что видно на экране.

Результат: скриншот снят (`artifacts/android-launch.png`), на нём диалог
«В приложении "Нарды" снова произошел сбой»; доска не показана.

- [x] **Step 4: Если чёрный экран или падение — собрать лог**

Run: `adb logcat -d -v time *:E | Select-String "Nardy|AndroidRuntime|mono|DOTNET"`
Run: `adb logcat -d > artifacts\android-launch.logcat.txt`
Expected: ошибка найдена и описана; код не правится до согласования с владельцем.

Результат: `FATAL EXCEPTION: main`, `IllegalStateException: You need to use a Theme.AppCompat
theme (or descendant) with this activity` в `AvaloniaActivity.onCreate` (MainActivity).
Полный лог — `artifacts/android-launch.logcat.txt`. Код не менялся.

- [ ] **Step 5: Если сборка `-t:Run` не работает — вставить полный вывод ошибки**

Не применимо: `-t:Run` отработал, сборка прошла. Пункт оставлен `[ ]`.

---

### Task 4: Отчёт и решение

**Files:** нет изменений.

- [x] **Step 1: Перечислить, что сработало и что нет**

- [x] **Step 2: Отметить, какие пункты плана остались `[ ]`**

- [x] **Step 3: Предложить следующий шаг (запуск/гипотеза исправления), не начиная правки без команды**

---

### Task 5: Исправить тему AppCompat для MainActivity (сделано 16.12.2026 в аудите 07)

**Files:**
- Modify: `src/Nardy.App.Android/MainActivity.cs` — `[Activity(..., Theme = "@style/Theme.AppCompat.NoActionBar", ...)]`
- Test: `tests/Nardy.App.Tests/LifetimeTests.cs` — `Android_активность_имеет_тему_AppCompat`

**Причина:** `MainActivity : AvaloniaMainActivity` наследует `AppCompatActivity`; в манифесте
и атрибуте `[Activity]` тема `Theme.AppCompat` не задана → `IllegalStateException` в
`AvaloniaActivity.onCreate` (`setContentView`). `Avalonia.Android 11.3.23` зависит от
`Xamarin.AndroidX.AppCompat 1.6.1.5`, тема доступна.

- [x] **Step 1: Согласовать с владельцем выбранный вариант исправления**

- [x] **Step 2: Написать падающий тест (если применимо) по test-driven-development**

- [x] **Step 3: Внести минимальное исправление темы**

- [x] **Step 4: Пересобрать и повторить `dotnet build ... -t:Run`, снять скриншот и лог**

- [x] **Step 5: Проверить, что доска отображается и приложение не падает**

**Результат 16.12.2026:** коммит `58bfe9b`; тест красный до правки, зелёный после;
`dotnet test` — Nardy.Tests 515/6, Nardy.App.Tests 141 passed; приложение запускается
(`ru.nardyengine.app`, PID, foreground `MainActivity`), тапы «Бросить кубики» и ход
13→9 через `adb shell input tap` выполнены, поворот в ландшафт и обратно — без падения;
скриншоты `artifacts/android-01-launch.png`, `android-02-dice.png`, `android-03-landscape.png`,
`android-04-select.png`, `android-05-move.png`. Замечен новый дефект: в портрете доска
сжата фиксированной колонкой 320 dp (`GameScreen.axaml`), в ландшафте корректна — отчёт
`docs/superpowers/reports/2026-12-16-full-audit.md`.
