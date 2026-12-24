# Этап 36: сетевой бросок без повтора, снятие шашки по сети и подсветка в ход ИИ — спека

**Статус:** выполнено (24.12.2026).

**Задача.** Владелец сообщил о трёх дефектах:
1. Игра по Wi-Fi (компьютер-ведущий, телефон-гость): кубики выпали, игрок походил один раз — анимация броска повторяется ещё раз, показывая «потухший» кубик; за ход бросок анимируется дважды.
2. Игра по Wi-Fi, короткие нарды: у игрока все шашки в доме, выпала 6; правильный ход чёрными — снятие шашки с 19 — не выполняется, показывается «Некорректный ход.».
3. Игра с ИИ: в ход соперника загораются кольца на шашках человека, которыми он сможет пойти, хотя ход ещё не его и анимации хода соперника и броска его кубиков не завершены.

**Причины (по коду).**
1. `NetworkGameSnapshot` не несёт номер броска, а `MainViewModel.Network.cs:ApplyNetworkSnapshot` безусловно делает `_rollId++` на каждый `state_update`. `BoardAnimator.SetTarget` считает смену `RollId` при непустых кубиках новым броском (`DiceRollAnimation.ShouldStart`), поэтому гость заново проигрывает бросок после каждого снимка в том же ходе; кубик к этому моменту уже помечен `Used` (`BuildDice`), отсюда «потухший». Дополнительно гость всегда ставит `_rollByHuman = false`, из-за чего его собственный бросок летит со стороны соперника, а звук броска (`RefreshFeedback`) повторяется на каждый снимок.
2. `NetworkMove.FromMove` для `IsBearOff` записывает `From = 0`, а `NetworkMove.ToMove` для `IsBearOff` требует `From` в 1..24 — получается `Move.None`, и ведущий отвечает «Некорректный ход.» (`MainViewModel.Network.cs:OnNetworkMoveRequested`). Это же ломает `TurnMoves` с выбросом в снимках (`NetworkGameSnapshot.Restore`) и повторную проверку цепочки (`ValidateNetworkMoveChain`). Правило Core верно: `ShortRules.GetStepMoves` разрешает `Move.BearOff(Point 19, 6)` (собственный номер чёрных 6, `destination == 0`), тест `Чёрные_выбрасывают_шашку_с_пункта_19_кубиком_6` зелёный.
3. После хода ИИ и автоброска человека в `MainViewModel` сразу строится снимок с `MovablePoints`/`BarMovable`, а `BoardAnimator` в промежуточных кадрах перекрывает только шашки и кубики (`WithCheckersOf`, `WithDiceOf`, `BoardMotion.SnapshotWith`) — интерактивная подсветка будущего хода человека остаётся видна во время полёта шашек ИИ и броска кубиков человека.

**Решение.**
1. В `NetworkGameSnapshot` добавить `RollId` (`long`); ведущий пишет в него `_rollId` (`BuildNetworkSnapshot`). Гость в `ApplyNetworkSnapshot` берёт номер от ведущего, поэтому снимки одного хода не запускают бросок заново. Для совместимости со старым ведущим без поля (`RollId == 0`) номер увеличивается только при пустом `TurnMoves` и наличии кубиков. `_rollByHuman = _turnActor == _human`. Версия протокола не меняется: поле необязательное и старые/новые сборки совместимы.
2. `NetworkMove.FromMove` сохраняет `From` для выброса (`From = move.IsBarEntry || move.IsPass ? 0 : move.From.Number`); XML-док `From` уточняется. `ToMove` уже восстанавливает `Move.BearOff(Point.FromNumber(From), Die)`.
3. В `BoardAnimator` добавить `WithoutInteractiveHighlights` (очищает `SelectedPoint`, `BarSelected`, `TargetPoints`, `HomeIsTarget`, `MovablePoints`, `BarMovable`, `HintArrows`) и использовать его для шагов `BoardMotion.BuildSteps` и промежуточных `Display` при броске/полёте; в покое (`_target`, `Settle`, `ReduceMotion`) показывается полный снимок. Состояние партии и правила остаются в `Core`/модели представления (backend.md §6).

**Тесты.**
- `NetworkLayerTests`: round-trip `NetworkMove.FromMove(Move.BearOff(19, 6)).ToMove()`; восстановление снимка с `TurnMoves`, содержащим выброс.
- `NetworkGameTests`: номер броска ведущего и гостя совпадает; снимок после шага ведущего в том же ходе не меняет номер броска у гостя.
- `BoardAnimatorTests`: во время полёта шашек и во время броска кубиков человека `Display` не содержит `MovablePoints`/`BarMovable`/выбора/целей; после завершения анимации показывается целевой снимок с подсветкой.

**Ограничения.** Смешанные версии: новый гость со старым ведущим получает выброс корректно (ведущий принимает `From` 1..24) и без повтора анимации (fallback по пустому `TurnMoves`); старый гость с новым ведущим по-прежнему не может снять шашку по сети — это его прежнее поведение. Сетевая проверка на реальных устройствах в этом этапе не выполняется, только тесты и `--smoke`/`--render`.

**Результаты (24.12.2026).**
- `NetworkMessage.cs`: `NetworkMove.FromMove` сохраняет `From` для выброса; в `NetworkGameSnapshot` добавлен `RollId`.
- `MainViewModel.Network.cs`: ведущий пишет `RollId` в снимок; гость берёт номер броска из снимка (fallback для старого ведущего по пустому `TurnMoves`) и ставит `_rollByHuman = _turnActor == _human`.
- `BoardAnimator.cs`: добавлен `WithoutInteractiveHighlights`; шаги полёта и промежуточные кадры броска показываются без колец/выбора/целей, в покое — полный снимок.
- Тесты добавлены: `NetworkLayerTests` (round-trip `Move.BearOff(19, 6)`, восстановление снимка с выбросом), `NetworkGameTests` (номер броска ведущего и гостя, сохранение номера после шага, `RollByHuman` гостя), `BoardAnimatorTests` (скрытие и возврат подсветки во время/после броска и полёта, включая сценарий «ход соперника + бросок человека»).
- `check.ps1`: сборка — 0 ошибок, 0 предупреждений; `Nardy.Tests` — 546 пройдено, 6 пропущено (известные `short.onnx` и `WildbgStrengthTests`); `Nardy.App.Tests` — 728/728; `SMOKE: OK`; `RENDER` `artifacts/check.png` 1100×660; «ПРОВЕРКА ПРОЙДЕНА».
- Полная проверка перед релизом `NARDY_STRENGTH=1 check.ps1 -Restore`: `Nardy.Tests` — 550 пройдено, 2 пропущено (`short.onnx`), `Nardy.App.Tests` — 728/728, `SMOKE: OK`, `RENDER` 1100×660, «ПРОВЕРКА ПРОЙДЕНА».
- Версия по умолчанию поднята до `0.2.2` (`Directory.Build.props`, Android defaults, `ProductionTests`, `docs/05-development.md`, `docs/08-known-issues.md`). Коммит `5930e95` в `main`: CI run `51649922907` — success; Release run `51649922945` — success (version → verify → publish win-x64/linux-x64/osx-x64/osx-arm64, android, release). Опубликован `v0.2.2` (Latest, не prerelease): `latest/update.json` — `0.2.2`/`v0.2.2`, commit `5930e95…`, 5 платформ; APK — `versionName 0.2.2`, `versionCode 31`, отпечаток `015fe30682a0e146548921c1128eed519295308c4eabab9fca8dababe7d2b0aa`; все ассеты и `.asc` на месте. Локальная проверка GPG не выполнялась: `gpg` в окружении не установлен.
