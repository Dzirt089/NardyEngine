# Этап 39: информативная статистика с графиками в стиле итога партии — план

**Spec:** `docs/superpowers/specs/39-informative-stats-charts-spec.md`

- [x] Шаг 1: `GameRecord` — `GamePipPoint` и `PipHistory`; запись в `RecordGame`.
- [x] Шаг 2: `MatchStatistics` — `LastGame`, `RecentRecords`, `WinRateTrend`, `DiceSeries`, средние; тесты.
- [x] Шаг 3: `MainViewModel.Stats.cs` — новые свойства и форматирование; `StatsTrendChart`.
- [x] Шаг 4: `StatsView.axaml` — новые карточки и графики; `LayoutTests`.
- [x] Шаг 5: тесты статистики, сборка, `check.ps1`, результаты в спеку.
- [x] Шаг 6: версия `0.2.4`, полная проверка `NARDY_STRENGTH=1 .\check.ps1 -Restore`, коммит/push, CI и Release `v0.2.4` — success, документация `[skip ci]`.
