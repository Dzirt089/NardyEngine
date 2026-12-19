# Калибровка нейросетевых уровней 9 кю / 5 кю / 1 дан / 5 дан — 19.12.2026

**Статус:** завершено (этап 26, Task 7).
**Область:** `Nardy.Core` (`DifficultyLevel`), `Nardy.AI` (`NeuralMctsMoveSelector`, `AiFactory`), `tests/Nardy.Bench`, `tests/Nardy.Tests`, отчёты. `App`, `UI`, `Android`, `Desktop`, `release.yml`, `DECISIONS.md` не изменялись.
**Пакеты:** новых NuGet-пакетов нет. Слои соблюдены: `Core` не знает о сети/IO, `AI` синхронен, без логов и без `new Random()` (только инжектированный `Random`).

---

## 1. Исходные замеры (до правки)

Команда стенда (bash, из корня репозитория; для параллельного прогона использовался собранный `Nardy.Bench.exe`, аргументы те же):

```powershell
dotnet build tests\Nardy.Bench\Nardy.Bench.csproj --no-restore -m:1
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 10 --b 9 --games 40 --seed 20261219 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-baseline-short-10-9.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 9 --b 5 --games 40 --seed 20261220 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-baseline-short-9-5.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 5 --b 1d --games 40 --seed 20261221 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-baseline-short-5-1d.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 1d --b 5d --games 40 --seed 20261222 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-baseline-short-1d-5d.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant long --a 10 --b 9 --games 10 --seed 20261223 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-baseline-long-10-9.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant long --a 9 --b 5 --games 20 --seed 20261224 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-baseline-long-9-5.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant long --a 5 --b 1d --games 20 --seed 20261225 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-baseline-long-5-1d.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant long --a 1d --b 5d --games 10 --seed 20261226 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-baseline-long-1d-5d.csv
```

До правки стенд вообще отказывался запускать нейроуровни длинных нард (`Для длинных нард нейросетевых уровней нет (D-007)`) и умел загружать только `WildbgOnnxEvaluator`; для исходного замера long добавлена загрузка `OnnxEvaluator(NardyVariant.Long)` из `models/long.onnx` (алгоритм уровней при этом не менялся).

### Short (международные правила `ShortRules(false)`, 40 партий на пару)

| A vs B | N | Seed | Счёт A:B | Доля A | Elo classic | Примечание |
|---|---:|---:|---:|---:|---:|---|
| 10 кю vs 9 кю | 40 | 20261219 | 3:37 | 7.5 % | −436 | 9 кю резко сильнее 10 кю — граница OK |
| 9 кю vs 5 кю | 40 | 20261220 | 18:22 | 45.0 % | −35 | **неразличимы (<50 Elo)** |
| 5 кю vs 1 дан | 40 | 20261221 | 17:23 | 42.5 % | −52.5 | на грани 50 Elo |
| 1 дан vs 5 дан | 40 | 20261222 | 18:22 | 45.0 % | −35 | **неразличимы (<50 Elo)** |

### Long (`LongRules`, `models/long.onnx`)

| A vs B | N | Seed | Счёт A:B | Доля A | Elo classic | Примечание |
|---|---:|---:|---:|---:|---:|---|
| 10 кю vs 9 кю | 10 | 20261223 | 7:3 | 70.0 % | +147 | **старый 9 кю слабее 10 кю** |
| 9 кю vs 5 кю | 20 | 20261224 | 10:10 | 50.0 % | 0 | неразличимы |
| 5 кю vs 1 дан | 20 | 20261225 | 6:14 | 30.0 % | −147 | 1 дан сильнее |
| 1 дан vs 5 дан | 10 | 20261226 | 4:6 | 40.0 % | −70 | 5 дан чуть сильнее, выборка мала |

Неоконченных партий во всех сериях нет (`unfinished=0`).

---

## 2. Что изменено

### 2.1. `NeuralMctsMoveSelector` — детерминированный нейро-ожидаемый поиск

Прежний алгоритм при глубине 1/2/3 делал MCTS со случайными доигрываниями партии и жадными ходами соперника; случайные броски/доигрывания давали шум и ухудшали игру при глубине >1 (подтверждено baseline: 9/5, 1д/5д неразличимы; в long 9 кю проигрывал 10 кю).

Новая реализация:

- Корень — легальные первые шаги; для собственного хода перечисляются все оптимальные по числу кубиков продолжения (`EnumerateTurnEnds`), лист оценивается только `IPositionEvaluator` (эвристика как запасной вариант запрещена; неготовый оценщик — `DomainException`).
- Глубина — в ходах сторон: 1 — полный свой ход; 2 — свой ход + ожидание лучшего ответа соперника по всем/части исходов броска (`ExpectTurn`); при глубине >1 глубоко оценивается до `DeepEndpointLimit` лучших по быстрой оценке конечных позиций.
- Бюджет `PlayoutBudget` — максимум вызовов сети за один `SelectMove`; при исчерпании используются уже полученные оценки/жадный сетевой fallback, без эвристики.
- `SearchWidth` — сколько первых шагов-кандидатов (по быстрой оценке) доигрывается полно; 0 — все. Для short это даёт градацию: 9 кю жадный шаг (1), 5 кю два кандидата (2), 1 дан все (0).
- `SearchTemperature` / `RandomMovePercent` — калибровочные ослабления (в финальных профилях не используются: 0).
- `OpponentRollLimit` — сколько исходов броска соперника учитывать при глубине >1 (для long 4/21, для short 21).
- Детерминизм: при фиксированном seed выбор повторяется; случайность — только инжектированный `Random` (ничьи/температура/доля случайных ходов). Логов/IO/`DateTime` нет.

### 2.2. `DifficultyLevel` (общий набор уровней; short-параметры)

Добавлено свойство `SearchWidth`. Итоговые значения (short; long получает вариантный профиль в `AiFactory`, см. 2.3):

| Уровень | RankKyu | PlayoutBudget | SearchDepth | SearchWidth | RandomnessPercent | SportsRank / Title |
|---|---:|---:|---:|---:|---:|---|
| 9 кю (Apprentice) | 9 | 75 | 1 | 1 | 0 | КМС / Сильный любитель |
| 5 кю (Advanced) | 5 | 150 | 1 | 2 | 0 | КМС / Эксперт |
| 1 дан (Expert) | 0 | 250 | 1 | 0 | 0 | КМС / Мастер |
| 5 дан (Master) | −4 | 800 | 2 | 0 | 0 | КМС / Гроссмейстер |

Уровни без сети (`SearchWidth=0`) и их параметры не менялись.

### 2.3. `AiFactory` — вариантные профили нейропоиска

Для коротких нард используются значения `DifficultyLevel`. Для длинных — отдельный профиль (сеть слабее, поэтому параметры поиска иные; один набор подписей уровней сохранён):

| Уровень | Budget | Depth | Width | Temperature | RandomMovePercent | DeepEndpointLimit | OpponentRollLimit |
|---|---:|---:|---:|---:|---:|---:|---:|
| 9 кю | 800 | 2 | 0 | 0 | 0 | 2 | 4 |
| 5 кю | 1200 | 2 | 0 | 0 | 0 | 4 | 4 |
| 1 дан | 2000 | 2 | 0 | 0 | 0 | 8 | 4 |
| 5 дан | 8000 | 2 | 0 | 0 | 0 | 8 | 21 |

Подбор: перебирались ширина/бюджет/глубина, температура, доля случайных ходов, лимит исходов броска и лимит глубоких конечных позиций. Для long глубина 3 с доступным бюджетом устойчиво не выигрывала у глубины 2; повышение температуры/доли случайных ходов ослабляло уровни ниже 10 кю, поэтому от них отказались в пользу глубины 2 и `DeepEndpointLimit`.

### 2.4. Стенд и тесты

- `tests/Nardy.Bench/Program.cs`: загрузка long-модели (`OnnxEvaluator(NardyVariant.Long)` из `models/long.onnx`) в `match`/`decay`, снят запрет на long-нейроуровни.
- `tests/Nardy.Tests/Common/DifficultyLevelTests.cs`: обновлены ожидаемые калиброванные параметры (`Master.SearchDepth=2`, `Expert.SearchDepth=1`, `MechanismText` Expert — глубина 1, 250 оценок); добавлены проверки `SearchWidth`, положительных бюджета/глубины, нулевой ширины у не-нейро уровней.
- `tests/Nardy.Tests/AI/NeuralMctsMoveSelectorTests.cs`: добавлены проверки валидации новых параметров (`searchWidth`, `searchTemperature`, `randomMovePercent`, `deepEndpointLimit`), детерминизма температурного выбора, легальности при ширине 1 и при 100 % случайных ходов.

---

## 3. Финальные замеры (после правки)

Команды аналогичны §1 с `final-*` именами CSV:

```powershell
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 9 --b 5 --games 40 --seed 20261220 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-final-short-9-5.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 5 --b 1d --games 40 --seed 20261221 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-final-short-5-1d.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 1d --b 5d --games 40 --seed 20261222 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-final-short-1d-5d.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant short --a 10 --b 9 --games 4 --seed 20261219 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-final-short-10-9-4g.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant long --a 9 --b 5 --games 40 --seed 20261224 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-final-long-9-5.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant long --a 5 --b 1d --games 40 --seed 20261225 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-final-long-5-1d.csv
dotnet run --project tests\Nardy.Bench -m:1 -- match --variant long --a 1d --b 5d --games 20 --seed 20261226 --models models --out docs\superpowers\reports\calibration-raw\calibration-2026-12-19-final-long-1d-5d.csv
```

### Short (финал)

| A vs B | N | Seed | Счёт A:B | Доля A | Elo classic (A) | Вывод |
|---|---:|---:|---:|---:|---:|---|
| 10 кю vs 9 кю | 4 | 20261219 | 0:4 | 0 % | — | 9 кю сильнее (малая выборка) |
| 9 кю vs 5 кю | 40 | 20261220 | 16:24 | 40.0 % | −70 | 5 кю сильнее на ~70 Elo ✅ |
| 5 кю vs 1 дан | 40 | 20261221 | 13:27 | 32.5 % | −127 | 1 дан сильнее на ~127 Elo ✅ |
| 1 дан vs 5 дан | 40 | 20261222 | 16:24 | 40.0 % | −70 | 5 дан сильнее на ~70 Elo ✅ |

### Long (финал)

| A vs B | N | Seed | Счёт A:B | Доля A | Elo classic (A) | Вывод |
|---|---:|---:|---:|---:|---:|---|
| 9 кю vs 5 кю | 40 | 20261224 | 13:27 | 32.5 % | −127 | 5 кю сильнее на ~127 Elo ✅ |
| 5 кю vs 1 дан | 40 | 20261225 | 14:26 | 35.0 % | −108 | 1 дан сильнее на ~108 Elo ✅ |
| 1 дан vs 5 дан | 20 | 20261226 | 11:9 | 55.0 % | +35 | **5 дан по этой выборке не сильнее; различие не подтверждено** |

В ходе подбора (те же финальные профили 1 дан = L8/K4/b2000 и 5 дан = L8/K21/b8000, seeds 3401 и 3402, 10+20 партий) 5 дан выиграл 6:4 и 12:8; суммарно с финальной серией (50 партий) — 27:23 в пользу 5 дана (54 %, ~+28 Elo). Это **меньше 50 Elo и статистически не подтверждает** превосходство 5 дана над 1 даном на длинных нардах; сырые финальные файлы сохранены только по финальной серии, подборные числа приведены как ограничение и не выдаются за доказанную силу.

### Граница с 10 кю

- Short: после замены 9 кю на сетевой жадный шаг 10 кю проиграл 0:4 (4 партии, seed 20261219) — направление сохранено, выборка мала.
- Long: прямая серия «финальный 9 кю vs 10 кю» не снята (10 кю на long ≈ 100 с/партия). Косвенно: профиль 9 кю (L2/K4/b800) в подборе дал ~+127 Elo над глубиной 1 (120 партий), а глубина 1 сыграла с 10 кю 3:3 (6 партий). Утверждение «9 кю long > 10 кю» остаётся непроверенным напрямую.

---

## 4. Подписи уровней

`SportsRank`/`Title` **не завышались и не менялись**: для всех четырёх нейроуровней оставлены существующие подписи D-019:
«КМС / Сильный любитель» (9 кю), «КМС / Эксперт» (5 кю), «КМС / Мастер» (1 дан), «КМС / Гроссмейстер» (5 дан).

Основание: в шкале D-019 разряд `I разряд` соответствует 10 кю, а все нейроуровни по замерам выше 10 кю (short — прямо, 9 кю 37:3%; long — 9 кю выше глубины 1, но прямой матч с 10 кю не снят); более сильного разряда, чем КМС, в шкале нет. Описательные названия оставлены как ориентир, не официальное звание. Для long различие 1 дан → 5 дан статистически не подтверждено — в отчёте это зафиксировано, подписи выше существующих не поднимались; при дальнейшем ужесточении требований к long-5 дану подпись стоит пересмотреть после выборки ≥100 партий.

---

## 5. Проверки

```
dotnet build NardyEngine.sln --no-restore -m:1
Сборка успешно завершена. Предупреждений: 0, Ошибок: 0, 00:00:06.44

dotnet test tests\Nardy.Tests\Nardy.Tests.csproj --no-build --no-restore -m:1
Пройден! не пройдено 0, пройдено 546, пропущено 6, всего 552 (3 m 13 s)

dotnet test tests\Nardy.App.Tests\Nardy.App.Tests.csproj --no-build --no-restore -m:1
Пройден! не пройдено 0, пройдено 587, пропущено 0, всего 587 (3 s)
```

Пропущенные 6 — прежние `WildbgStrengthTests` (требуют `NARDY_STRENGTH=1`) и тесты контракта `short.onnx`, файла которого нет. Тесты не ослаблялись; обновлены только ожидания изменившихся параметров уровней и добавлены новые проверки.

---

## 6. Ограничения и что не проверено

- Long-выборки малы и шумны (20–40 партий; минимальная разница 50 Elo при 40 партиях статистически различается слабо). Для long 1 дан → 5 дан различие **не подтверждено** (финальная серия 11:9 в пользу 1 дана; суммарно с подбором +28 Elo, n=50).
- Прямой матч финального long 9 кю против MCTS 10 кю не проводился; long 10 кю дорог (~100 с/партия). Short 10/9 после правки — только 4 партии.
- `er`/`decay` для Short после правки не переснимались; калибровка выполнена матчами `match`.
- Сила против людей и абсолютные значения кю/дан не измерялись; подписи — ориентир, не спортивные звания.
- Android/Desktop `--smoke`/живые прогоны не запускались: App/головы не менялись, проверена сборка решения и тесты `Nardy.App.Tests`.
- Стоимость long 5 дана (бюджет 8000 оценок на ход) выше остальных нейроуровней; время хода в UI не замерялось.

---

## 7. Изменённые файлы

- `src/Nardy.AI/NeuralMctsMoveSelector.cs` — новый детерминированный нейропоиск.
- `src/Nardy.AI/AiFactory.cs` — передача `SearchWidth` и вариантные long-профили.
- `src/Nardy.Core/Common/DifficultyLevel.cs` — `SearchWidth`, калиброванные short-параметры.
- `tests/Nardy.Bench/Program.cs` — загрузка long-модели, разрешение long-нейроуровней.
- `tests/Nardy.Tests/Common/DifficultyLevelTests.cs`, `tests/Nardy.Tests/AI/NeuralMctsMoveSelectorTests.cs` — обновлённые/новые тесты.
- `docs/superpowers/reports/calibration-2026-12-19-neural.md` — этот отчёт.
- `docs/superpowers/reports/calibration-raw/calibration-2026-12-19-baseline-*.csv`, `...-final-*.csv` — сырые результаты.
