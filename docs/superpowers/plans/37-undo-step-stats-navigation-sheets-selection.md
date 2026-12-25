# Этап 37: откат по кубику, статистика с графиками, «О программе» на главном, кнопка «Назад», компактные шторки, защита выбора шашки — план

**Spec:** `docs/superpowers/specs/37-undo-step-stats-navigation-sheets-selection-spec.md`

- [x] Шаг 1: `src/Nardy.Core/Game/GameState.cs` — история шагов (`CanUndoLastMove`, `UndoLastMove`), очистка в `Roll`/`Resign`; тесты Core.
- [x] Шаг 2: `MainViewModel` — `_turnSteps`, пошаговый `Undo`, сброс истории в начале хода/партии/сети; `MainViewModel.Network.cs` — `CanUndo` для хоста/гостя, `undo_request`, `RequestNetworkUndo`, `OnNetworkUndoRequested`, `_networkTurnMoves` из снимка; сетевые сообщения и сервис/хост/клиент/фейк.
- [x] Шаг 3: тесты отката (обновить старые, добавить пошаговые, длинные нарды, сеть).
- [x] Шаг 4: `GameRecord` + `MatchStatistics` + запись всех режимов и длительности; тесты статистики и истории.
- [x] Шаг 5: экран статистики: `StatsView.axaml`, `StatsBarChart`/`StatsDonutChart`/`StatsTimelineChart`, команда/экран в `MainViewModel`, пункт в меню, тесты.
- [x] Шаг 6: «О программе» из меню на главный экран; `GoBack` и история экранов; `TopLevel.BackRequested`/клавиши; кнопки «Назад»; тесты навигации/раскладки.
- [x] Шаг 7: компактные шторки в `GameScreen.axaml.cs`, тесты раскладки/размеров.
- [x] Шаг 8: защита выбора шашки в `OnBoardClick`; тесты всех режимов.
- [x] Шаг 9: сборка, тесты, `check.ps1` (`--smoke`, `--render`), записать результаты в спеку.
- [x] Шаг 10: версия `0.2.3` (`Directory.Build.props`, Android csproj, `ProductionTests`, `docs/05-development.md`, `docs/08-known-issues.md`), полная проверка `NARDY_STRENGTH=1 .\check.ps1 -Restore`.
- [x] Шаг 11: коммит и push в `main`; проверить CI и Release workflow, выпуск `v0.2.3`, ассеты и `latest/update.json`; при падении исправить и повторить.
- [x] Шаг 12: обновить спеку/план результатами релиза и запушить документацию с `[skip ci]`.
