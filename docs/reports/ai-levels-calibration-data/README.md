# Данные калибровки уровней Nardy Engine

Этот каталог — пояснение к данным, на которых основан отчёт `docs/reports/ai-levels-calibration.md`.
Сами сырые CSV лежат в `docs/superpowers/reports/calibration-raw/` и отслеживаются git.

## Состав данных

### Серии 19.12.2026 (этап 26, текущие профили)

Формат CSV (одна строка — одна серия):

```text
variant,levelA,levelB,games,seed,decayA,decayB,winsA,winsB,unfinished,winRateA,eloDiffTable1pt,eloDiffClassic,ratingAStart,ratingAEnd,ratingBStart,ratingBEnd
```

`baseline-*` — замеры до переписывания нейропоиска и калибровки; `final-*` — после:

| Файл | Вариант | Пара | Партий | Seed | Счёт A:B | Elo classic A |
|---|---|---|---:|---:|---:|---:|
| `calibration-2026-12-19-baseline-short-10-9.csv` | short | 10 кю vs 9 кю | 40 | 20261219 | 3:37 | −436.4 |
| `calibration-2026-12-19-baseline-short-9-5.csv` | short | 9 кю vs 5 кю | 40 | 20261220 | 18:22 | −34.9 |
| `calibration-2026-12-19-baseline-short-5-1d.csv` | short | 5 кю vs 1 дан | 40 | 20261221 | 17:23 | −52.5 |
| `calibration-2026-12-19-baseline-short-1d-5d.csv` | short | 1 дан vs 5 дан | 40 | 20261222 | 18:22 | −34.9 |
| `calibration-2026-12-19-baseline-long-10-9.csv` | long | 10 кю vs 9 кю | 10 | 20261223 | 7:3 | +147.2 |
| `calibration-2026-12-19-baseline-long-9-5.csv` | long | 9 кю vs 5 кю | 20 | 20261224 | 10:10 | 0.0 |
| `calibration-2026-12-19-baseline-long-5-1d.csv` | long | 5 кю vs 1 дан | 20 | 20261225 | 6:14 | −147.2 |
| `calibration-2026-12-19-baseline-long-1d-5d.csv` | long | 1 дан vs 5 дан | 10 | 20261226 | 4:6 | −70.4 |
| `calibration-2026-12-19-final-short-10-9-4g.csv` | short | 10 кю vs 9 кю | 4 | 20261219 | 0:4 | — |
| `calibration-2026-12-19-final-short-9-5.csv` | short | 9 кю vs 5 кю | 40 | 20261220 | 16:24 | −70.4 |
| `calibration-2026-12-19-final-short-5-1d.csv` | short | 5 кю vs 1 дан | 40 | 20261221 | 13:27 | −127.0 |
| `calibration-2026-12-19-final-short-1d-5d.csv` | short | 1 дан vs 5 дан | 40 | 20261222 | 16:24 | −70.4 |
| `calibration-2026-12-19-final-long-9-5.csv` | long | 9 кю vs 5 кю | 40 | 20261224 | 13:27 | −127.0 |
| `calibration-2026-12-19-final-long-5-1d.csv` | long | 5 кю vs 1 дан | 40 | 20261225 | 14:26 | −107.5 |
| `calibration-2026-12-19-final-long-1d-5d.csv` | long | 1 дан vs 5 дан | 20 | 20261226 | 11:9 | +34.9 |

Итого по 15 файлам: 444 партии (short 284, long 160), `unfinished=0`.

### Исторические данные 16.12.2026

`decay-long.csv`, `decay-short.csv`, `er-short.csv`, `experiment-budget400.csv`, `matches-long.csv`, `matches-short.csv`, `matches-short-after-fix.csv` — замеры нижних уровней и истории правки бюджета 15 кю (200 → 400), описаны в `docs/superpowers/reports/calibration-2026-12-16.md`.

## Как воспроизвести

Из корня репозитория:

```powershell
dotnet build tests\Nardy.Bench\Nardy.Bench.csproj --no-restore -m:1
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 9 --b 5 --games 40 --seed 20261220 --models models --out out.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant long --a 1d --b 5d --games 20 --seed 20261226 --models models --out out-long.csv
```

Правила: short — `ShortRules(closedPointBlocksPassage: false)`, long — `LongRules`. Цвета чередуются, seed селекторов A/B и кубиков вычисляются из `seed` (см. `tests/Nardy.Bench/Calibration/MatchLab.cs`). Лимит партии — 4000 ходов; партии без победителя попадают в `unfinished`. Для диагностики оценки wildbg против эвристики: `NARDY_STRENGTH=1` и тесты `WildbgStrengthTests`.

Полные команды всех серий — в `docs/superpowers/reports/calibration-2026-12-19-neural.md` §1 и §3.
