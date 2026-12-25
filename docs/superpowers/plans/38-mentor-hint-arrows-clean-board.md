# Этап 38: чистые стрелки подсказок наставника — план

**Spec:** `docs/superpowers/specs/38-mentor-hint-arrows-clean-board-spec.md`

- [x] Шаг 1: `HintArrow.Chain` — слияние последовательных шагов одной шашки; тесты.
- [x] Шаг 2: `MainViewModel.Mentor.cs`/`.Feel.cs`/`MainViewModel.cs` — применять `Chain` к подсказке и стрелкам соперника; при активной подсказке скрывать `OpponentArrows` и `LastMovePoints`; `BoardAnimator.WithoutInteractiveHighlights` чистит их; тесты.
- [x] Шаг 3: `check.ps1`, результаты в спеку.
- [x] Шаг 4: релиз `v0.2.3` вместе с этапом 37 — CI и Release success, результаты записаны в спеку, документация отправлена `[skip ci]`.
