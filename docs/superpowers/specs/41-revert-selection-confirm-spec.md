# Этап 41: возврат стандартного поведения выбора шашки без подтверждения — спека

**Статус:** в работе (25.12.2026).

**Задача.** Владелец попросил откатить пункт 6 этапа 37 к стандартному поведению и убрать дополнительное подтверждение хода на свою шашку (этап 40): играть аккуратно, а для исправления случайного хода есть пошаговая отмена.

**Решение.**
1. Вернуть `MainViewModel.OnBoardClick` к поведению до этапа 37: если по выбранной шашке есть маршрут к цели (включая пункт с другой своей шашкой) — сразу выполнить ход `PlaySteps`; иначе снять выбор и выбрать новый источник (своя шашка с легальным ходом / бар), если он есть.
2. Удалить отложенный ход (`_pendingRoute`, `HasPendingMove`, `PendingMoveText`, `PendingMoveCommand`, `ConfirmPendingMove`) и кнопку подтверждения из `GameScreen.axaml`; `ClearSelectionIfAny` оставить для `Esc`/снятия выбора.
3. Тесты `SelectionSafetyTests` переписать под стандартное поведение: тап по цели на своей шашке сразу делает ход; тап по другой своей шашке вне целей переключает выбор; партия с другом — аналогично. Убрать тест раскладки про кнопку подтверждения и проверить, что её токенов нет в `GameScreen.axaml`. В спеках 37 и 40 отметить откат.
4. Поднять версию до `0.2.5`, прогнать `NARDY_STRENGTH=1 .\check.ps1 -Restore`, закоммитить/запушить, проверить CI и Release, выпустить `v0.2.5`.

**Результаты (25.12.2026).**
- `MainViewModel.OnBoardClick` возвращён к стандартному поведению (тап по легальной цели, включая свою шашку, сразу делает ход; тап по другой своей шашке вне целей переключает выбор). Удалены `_pendingRoute`, `HasPendingMove`, `PendingMoveText`, `PendingMoveCommand`, `ConfirmPendingMove`, кнопка подтверждения из `GameScreen.axaml`. `ClearSelectionIfAny` оставлен для `Esc`.
- `SelectionSafetyTests` переписаны под стандартное поведение (10 сценариев, ИИ и друг), `LayoutTests` проверяет отсутствие `PendingMove` в панели действий; в спеках/планах 37 и 40 отмечен откат.
- Версия поднята до `0.2.5` (`Directory.Build.props`, Android defaults, `ProductionTests`, `docs/05-development.md`, `docs/08-known-issues.md`). `NARDY_STRENGTH=1 .\check.ps1 -Restore` — «ПРОВЕРКА ПРОЙДЕНА»: сборка 0 ошибок/0 предупреждений, `Nardy.Tests` 557/559 (2 пропуска `short.onnx`), `Nardy.App.Tests` 782/782, `SMOKE: OK`, `RENDER` 1100×660.
- Коммит `85fada7` в `main`: CI run `51840016274` — success (Linux, Windows, Android); Release run `51840016194` — success (version → verify → publish win-x64/linux-x64/osx-x64/osx-arm64 → android → release). Опубликован `v0.2.5` (Latest, не prerelease): `latest/update.json` — `0.2.5`/`v0.2.5`, commit `85fada7…`, 5 платформ; APK — `versionName 0.2.5`, `versionCode 34`, отпечаток `015fe30682a0e146548921c1128eed519295308c4eabab9fca8dababe7d2b0aa`, SHA-256 `2bf54bd6…65a45a` совпал с `SHA256SUMS.txt`; все ассеты, `.asc` и `nardy-release-key.asc` на месте. Локальная проверка GPG не выполнялась: `gpg` в окружении не установлен.
