# 09 — Экран не гаснет во время игры (Android)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.
> Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** во время партии на Android экран не гаснет: `MainActivity` ставит флаг окна `WindowManagerFlags.KeepScreenOn`.

**Architecture:** изменение только в Android-голове `src/Nardy.App.Android/MainActivity.cs`; `Nardy.App`, `Core`, `AI` не трогаем; новых пакетов нет. Флаг ставится на уровне окна в `OnCreate` после `base.OnCreate` — действует, пока активность на экране; стандартный приём Android, жизненный цикл (сворачивание/возврат) не меняется.

**Tech Stack:** .NET 8 (`net8.0-android34.0`), Avalonia.Android 11.3.23, Android SDK API 34, ADB.

**Spec:** `docs/superpowers/specs/09-keep-screen-on-spec.md`, `AGENTS.md`, `backend.md` §1/§6, `DECISIONS.md` (D-012).

## Global Constraints

- Изменения только в `src/Nardy.App.Android` (и документации/плане); `Nardy.App`, `Core`, `AI` не менять.
- Новых пакетов нет (backend.md §9).
- Комментарии на русском, объясняют почему (backend.md §5).
- Перед словом «готово» — реальный вывод команд (verification-before-completion).

---

### Task 1: Флаг KeepScreenOn в MainActivity

**Files:**
- Modify: `src/Nardy.App.Android/MainActivity.cs`

- [x] **Step 1: Добавить using Android.OS и Android.Views**

`Bundle` — из `Android.OS`, `WindowManagerFlags` — из `Android.Views`.

- [x] **Step 2: Переопределить OnCreate(Bundle? savedInstanceState)**

После `base.OnCreate(savedInstanceState)` вызвать `Window?.AddFlags(WindowManagerFlags.KeepScreenOn);` с комментарием на русском, почему флаг ставится здесь (экран не гаснет во время партии).

- [x] **Step 3: Проверить, что базовый OnCreate вызывается корректно**

`MainActivity : AvaloniaMainActivity` (не generic `<App>`); `base.OnCreate(savedInstanceState)` — первым вызовом.

---

### Task 2: Документация проверки

**Files:**
- Modify: `docs/05-development.md`

- [x] **Step 1: Добавить строку проверки флага на устройстве**

`adb shell dumpsys window | findstr /i "KEEP_SCREEN_ON"` или `adb shell dumpsys power | findstr /i "mWakefulness"`.

---

### Task 3: Сборка и проверка на устройстве

- [x] **Step 1: `adb devices` → устройство в статусе `device`** (иначе остановиться и сообщить). → `WKUYD22914002755	device`.
- [x] **Step 2: `dotnet build NardyEngine.sln --no-restore -m:1`** — Desktop не сломан (0 ошибок/предупреждений). → 0/0, 3.06 с.
- [x] **Step 3: `dotnet build src\Nardy.App.Android -c Debug -t:Run -m:1`** — установка и запуск на телефоне. → 0 ошибок (3 JAVAC-предупреждения), PID 11758, `MainActivity` на переднем плане.
- [x] **Step 4: Проверить флаг в `dumpsys window` / `dumpsys power`; при возможности — тест с уменьшенным таймаутом экрана (30 с) и восстановлением прежнего значения.** → `fl=KEEP_SCREEN_ON` в атрибутах окна; при `screen_off_timeout=30000` через 40 с без касаний `mWakefulness=Awake`, фокус на `MainActivity`; таймаут восстановлен (600000).
- [x] **Step 5: Проверить сворачивание/возврат приложения (жизненный цикл не сломан).** → HOME → лаунчер; возврат → PID 11758, `MainActivity`, флаг на месте.

---

### Task 4: Фиксация

- [x] **Step 1: Отметить пункты плана `[x]` по факту.**
- [x] **Step 2: Коммит `feat(android): keep screen on during game`, `git log --oneline -3`.**

---

## Результат

Экран не гаснет во время игры: `MainActivity.OnCreate` после `base.OnCreate` вызывает `Window?.AddFlags(WindowManagerFlags.KeepScreenOn)`. Проверено на устройстве `WKUYD22914002755` (Android 12/API 31): `dumpsys window` показывает `fl=KEEP_SCREEN_ON` у окна `MainActivity`; при системном таймауте экрана 30 с после 40 с без касаний `mWakefulness=Awake` и фокус остаётся на приложении; после сворачивания и возврата флаг сохраняется, PID и активность прежние. Desktop-решение собирается без ошибок и предупреждений. Ручная проверка 2–3 минуты без касаний на реальном устройстве остаётся за владельцем (в исследовании проверен ускоренный вариант с таймаутом 30 с).
