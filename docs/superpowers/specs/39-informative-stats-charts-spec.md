# Этап 39: информативная статистика с графиками в стиле итога партии — спека

**Статус:** в работе (25.12.2026).

**Задача.** Сделать экран «Статистика» информативнее и ближе по виду к итогу партии: добавить графики динамики и сравнения с соперником, карточку последней партии с графиком пипсов (как в результате после партии), средние показатели и список последних партий.

**Решение.**
1. `GameRecord` (`src/Nardy.App/Services/GameRecord.cs`): сохранять историю пипсов партии — `GamePipPoint[] PipHistory` (init-свойство со значением по умолчанию, старые `history.json` читаются). Новый `GamePipPoint(int Human, int Opponent)` в Services.
2. `MatchStatistics` (`src/Nardy.App/Services/MatchStatistics.cs`): добавить в `MatchStats`:
   - `LastGame` (последняя запись или `null`), `RecentRecords` (последние 5 записей, новые сверху);
   - `WinRateTrend` (`StatsTrendPoint(GameNumber, WinRatePercent)` — накопительная доля побед по последним 20 партиям);
   - `DiceSeries` (`StatsDicePoint(HumanPips, OpponentPips)` — кубики по последним 12 партиям);
   - средние: `AverageDurationSeconds`, `AverageMoves`, `AverageMistakes`, `AverageHints`.
   `MatchStats.Empty` дополнить пустыми значениями.
3. `MainViewModel.Progress.cs`: в `RecordGame` записывать `PipHistory = _pipHistory.Select(p => new GamePipPoint(p.Human, p.Opponent)).ToArray()`.
4. `MainViewModel.Stats.cs`: новые свойства для экрана — `StatsWinRateTrend`, `StatsDiceSeries` (маппинг в `PipSample` для `PipChart`), `StatsRecentRows` (последние 5 партий строкой: дата, режим, уровень, итог, ходы, ошибки), `StatsAverageDurationText`, `StatsAverageMovesText`, `StatsAverageMistakesText`, `StatsAverageHintsText`, карточка последней партии: `HasLastGame`, `HasLastGamePips`, `ULLastGameTitleText`, `LastGameResultText`, `LastGameDetailsText`, `LastGameMentorText`, `LastGameDiceText`, `LastGameLegendFirst/Second`, `LastGamePips` (`IReadOnlyList<PipSample>`).
5. Новый контрол `StatsTrendChart` (Avalonia `DrawingContext`, по образцу `PipChart`): линия накопительной доли побед с сеткой 0/50/100 % и точками.
6. `StatsView.axaml`: карточки «Динамика побед» (`StatsTrendChart`), «Кубики: вы и соперник» (`PipChart` на `StatsDiceSeries`), «Последняя партия» (заголовок, итог, `PipChart` по `LastGamePips`, подробности, наставник, кубики), плитки средних показателей, список последних партий; существующие диаграммы по режимам/уровням/вариантам и кольцо сохраняются.

**Тесты.** `MatchStatisticsTests` — тренд, серия кубиков, последняя партия, последние записи, средние; `StatisticsRecordingTests` — запись `PipHistory`, заполнение новых свойств экрана; `LayoutTests` — токены новых карточек/контролов; `check.ps1`.

**Результаты (25.12.2026).**
- `GameRecord`: `GamePipPoint` и `PipHistory` (nullable, чтобы старые записи и пустые истории сохраняли равенство после JSON); `RecordGame` пишет историю пипсов.
- `MatchStatistics`: `LastGame`, `RecentRecords` (5), `WinRateTrend` (20), `DiceSeries` (12), `AverageDurationSeconds`, `AverageMoves`, `AverageMistakes`, `AverageHints`; `MatchStats.Empty` обновлён.
- `MainViewModel.Stats.cs`: `StatsWinRateTrend`, `StatsDiceSeries`, `StatsRecentRows`, средние тексты, карточка последней партии (`HasLastGame`, `HasLastGamePips`, `LastGamePips`, `LastGameTitleText`, `LastGameResultText`, `LastGameDetailsText`, `LastGameMentorText`, `LastGameDiceText`, `LastGameRollsText`, легенды).
- Новый контрол `StatsTrendChart`; `StatsView.axaml` дополнен карточками «Динамика побед», «Кубики: вы и соперник» (`PipChart`), «Средние показатели», «Последняя партия» с графиком пипсов и списком последних партий.
- Тесты: `MatchStatisticsTests` (5 новых), `StatisticsRecordingTests` (2 новых), `LayoutTests` (1 новый). Сборка 0 ошибок/0 предупреждений; `Nardy.Tests` — 553 пройдено, 6 пропущено; `Nardy.App.Tests` — 784/784; `SMOKE: OK`; `RENDER` 1100×660; «ПРОВЕРКА ПРОЙДЕНА».
