# Этап 36: сетевой бросок без повтора, снятие шашки по сети и подсветка в ход ИИ — план

**Spec:** `docs/superpowers/specs/36-network-roll-bearoff-highlight-spec.md`

- [x] Шаг 1: `src/Nardy.App/Services/Network/NetworkMessage.cs` — `NetworkMove.FromMove` сохраняет `From` для выброса, уточнить XML-док; в `NetworkGameSnapshot` добавить `RollId`.
- [x] Шаг 2: `src/Nardy.App/ViewModels/MainViewModel.Network.cs` — ведущий пишет `RollId` в снимок; гость берёт номер броска из снимка (fallback для старого ведущего) и ставит `_rollByHuman = _turnActor == _human`.
- [x] Шаг 3: `src/Nardy.App/Controls/BoardAnimator.cs` — `WithoutInteractiveHighlights` для шагов полёта и промежуточных кадров броска; в покое полный снимок.
- [x] Шаг 4: тесты `NetworkLayerTests`, `NetworkGameTests`, `BoardAnimatorTests` на все три дефекта.
- [x] Шаг 5: сборка и тесты (`dotnet build`/`dotnet test`), `--smoke`, `--render`; записать результаты в спеку.
- [x] Шаг 6: версия по умолчанию `0.2.2` (`Directory.Build.props`, Android csproj, `ProductionTests`, `docs/05-development.md`, `docs/08-known-issues.md`), полная проверка с `NARDY_STRENGTH=1`.
- [x] Шаг 7: коммит и push в `main`; проверить CI и Release workflow, выпуск `v0.2.2`, ассеты и `latest/update.json`; при падении исправить и повторить.
- [x] Шаг 8: обновить спеку/план результатами релиза и запушить документацию с `[skip ci]`.
