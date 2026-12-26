# Этап 46: несколько партий в одной Wi-Fi-комнате — план

**Spec:** `docs/superpowers/specs/46-wifi-room-rematch-spec.md`

- [x] Шаг 1: `MainViewModel.Network` — запуск новой партии ведущим в той же комнате, сброс прогресса гостя при переходе к новой партии; `NewGame()` и `CanStartNewGame` в модели.
- [x] Шаг 2: `GameScreen.axaml` — видимость кнопки новой партии и подсказка гостю; обновить `RefreshArena`.
- [x] Шаг 3: тесты повторной партии в `NetworkGameTests`, проверка разметки; сборка и `NARDY_STRENGTH=1 .\check.ps1 -Restore`.
- [ ] Шаг 4: версия `0.2.11`, полная проверка, коммит/push в `main`, CI и Release `v0.2.11`, итоги в спеке и плане `[skip ci]`.
