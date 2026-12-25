# Этап 40: исправление регрессии — ход тапом на свою шашку через подтверждение — план

**Spec:** `docs/superpowers/specs/40-selection-stack-confirm-spec.md`

- [x] Шаг 1: `MainViewModel.cs` — `_pendingRoute`, `HasPendingMove`, `PendingMoveText`, `PendingMoveCommand`, `ConfirmPendingMove`, сброс в `ClearSelection`, заполнение в `OnBoardClick`, уведомления в `RaiseCommandStates`.
- [x] Шаг 2: `GameScreen.axaml` — кнопка подтверждения в панели действий; тест раскладки.
- [x] Шаг 3: `SelectionSafetyTests` — новые сценарии; прогон тестов и `check.ps1`, результаты в спеку.
- [x] Шаг 4: релиз `v0.2.4` вместе с этапом 39 — CI и Release success, результаты записаны в спеку, документация отправлена `[skip ci]`.
- [x] Отменено этапом 41: подтверждение и отложенный ход удалены, поведение выбора шашки возвращено к стандартному.
