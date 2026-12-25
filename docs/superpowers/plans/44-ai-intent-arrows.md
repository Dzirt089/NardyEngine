# Этап 44: стрелки намерения ИИ после броска кубиков и до хода — план

**Spec:** `docs/superpowers/specs/44-ai-intent-arrows-spec.md`

- [x] Шаг 1: `BoardSnapshot`, `BoardPainter`, `MotionPacing` — поле `PlannedArrows`, отрисовка и пауза намерения.
- [x] Шаг 2: `MainViewModel` — публикация снимка намерения в `ApplyAiPlan`, сбросы и учёт настройки; `BoardAnimator` — показ стрелок после кубиков и пауза до первого полёта.
- [x] Шаг 3: тесты `MotionPacingTests`, `BoardAnimatorTests`, `IntentArrowsTests`; сборка и `NARDY_STRENGTH=1 .\check.ps1 -Restore`.
- [ ] Шаг 4: версия `0.2.8`, полная проверка, коммит/push в `main`, CI и Release `v0.2.8`, итоги в спеке и плане `[skip ci]`.
