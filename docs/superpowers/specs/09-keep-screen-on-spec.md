# Спецификация 09 — экран не гаснет во время игры (Android)

**Дата:** 17.12.2026

## Цель

Во время партии на Android экран не должен гаснуть по системному таймауту.

## Решение

В `src/Nardy.App.Android/MainActivity.cs` переопределить `OnCreate(Bundle? savedInstanceState)`:
после `base.OnCreate(savedInstanceState)` вызвать `Window?.AddFlags(WindowManagerFlags.KeepScreenOn)`.
Флаг уровня окна действует, пока активность на экране; стандартный приём Android. Отдельное снятие в `OnPause`
не требуется: при сворачивании окно теряет фокус, при возврате флаг остаётся.

## Ограничения

- Изменения только в Android-голове (и документации/плане); `Nardy.App`, `Core`, `AI` не трогаем.
- Новых пакетов нет.
- Комментарий на русском: почему флаг ставится здесь.

## Критерии готовности

- `dotnet build NardyEngine.sln --no-restore -m:1` — без регрессий Desktop.
- `dotnet build src\Nardy.App.Android -c Debug -t:Run -m:1` — установлено и запущено на устройстве.
- В `docs/05-development.md` добавлена строка проверки (`dumpsys window` / `dumpsys power`).
- План `09-keep-screen-on.md` отмечен, коммит `feat(android): keep screen on during game`.
