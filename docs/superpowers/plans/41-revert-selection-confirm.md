# Этап 41: возврат стандартного поведения выбора шашки без подтверждения — план

**Spec:** `docs/superpowers/specs/41-revert-selection-confirm-spec.md`

- [x] Шаг 1: `MainViewModel.cs` — вернуть `OnBoardClick` этапа до 37, удалить `_pendingRoute`/`HasPendingMove`/`PendingMoveText`/`PendingMoveCommand`/`ConfirmPendingMove`; `GameScreen.axaml` — убрать кнопку подтверждения.
- [x] Шаг 2: `SelectionSafetyTests`, `LayoutTests` — переписать под стандартное поведение; спеки 37/40 — отметить откат.
- [x] Шаг 3: версия `0.2.5`, `NARDY_STRENGTH=1 .\check.ps1 -Restore`, коммит/push, CI и Release `v0.2.5`, документация `[skip ci]`.
