# Этап 41: возврат стандартного поведения выбора шашки без подтверждения — план

**Spec:** `docs/superpowers/specs/41-revert-selection-confirm-spec.md`

- [ ] Шаг 1: `MainViewModel.cs` — вернуть `OnBoardClick` этапа до 37, удалить `_pendingRoute`/`HasPendingMove`/`PendingMoveText`/`PendingMoveCommand`/`ConfirmPendingMove`; `GameScreen.axaml` — убрать кнопку подтверждения.
- [ ] Шаг 2: `SelectionSafetyTests`, `LayoutTests` — переписать под стандартное поведение; спеки 37/40 — отметить откат.
- [ ] Шаг 3: версия `0.2.5`, `NARDY_STRENGTH=1 .\check.ps1 -Restore`, коммит/push, CI и Release `v0.2.5`, документация `[skip ci]`.
