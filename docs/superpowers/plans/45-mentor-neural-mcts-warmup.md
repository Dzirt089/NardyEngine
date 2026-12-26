# Этап 45: Наставник на нейросетевом MCTS и фоновый предрасчёт подсказки — план

**Spec:** `docs/superpowers/specs/45-mentor-neural-mcts-warmup-spec.md`

- [x] Шаг 1: отмена в `IMoveSelector`, `NeuralMctsMoveSelector`, `MoveMentor.EnumerateTurns`; новый `MentorSearch` с нейросетевым MCTS и эвристическим откатом.
- [x] Шаг 2: фоновый предрасчёт, кэш и отмена подсказки в `MainViewModel.Mentor`; вызовы из жизненного цикла хода/сброса.
- [x] Шаг 3: тесты `MentorSearchTests`, `MentorTests`, `NeuralMctsMoveSelectorTests`; сборка и `NARDY_STRENGTH=1 .\check.ps1 -Restore`.
- [x] Шаг 4: версия `0.2.10`, полная проверка, коммит/push в `main`, CI и Release `v0.2.10`, итоги в спеке и плане `[skip ci]`.
