# Спецификация 01: Nardy.Core для коротких нард (Short Backgammon)

> Этап 1. Только каркас решения и слой `Nardy.Core` + модульные тесты.
> Без UI, AI, ONNX и длинных нард. Основание: `AGENTS.md`, `AGENTS_NARDY.md`, `backend.md`,
> `DECISIONS.md` (D-001…D-005), `NARDY_RULES.md`.

## 1. Границы этапа

- Входит: решение .NET 8 / C# 12, проекты `Nardy.Core` и `Nardy.Tests`, правила коротких нард.
- Не входит: `LongRules`, `Nardy.AI`, `Nardy.Problems`, `Nardy.App`, ONNX, куб удвоения, SGF, счёт матча.
- `Nardy.Core` ссылается только на `System.*`. Пакеты: только xunit, Microsoft.NET.Test.Sdk,
  xunit.runner.visualstudio (тесты). Все они уже перечислены/допустимы по `PROJECT.md` (xUnit 2.9.x);
  Microsoft.NET.Test.Sdk и xunit.runner.visualstudio — обязательная обвязка xUnit.
- Единое пространство имён проекта: `Nardy.Core` (file-scoped).

## 2. Решения этапа (фиксация неоднозначностей)

| Вопрос | Решение | Основание |
|---|---|---|
| Нумерация пунктов | Абсолютная, `Point.Index` 0..23; `Point.Number` = Index + 1 (1..24). `default(Point)` = пункт 1, валидная точка | AGENTS §2: `default(Point)` валиден |
| Бар и дом | Не `Point`; отдельные ячейки доски, адресуются цветом | AGENTS_NARDY §2 |
| Направление Белых | 24 → 1, дом: пункты 1..6 | Стандартная нотация |
| Направление Чёрных | 1 → 24, дом: пункты 19..24 | Зеркально |
| Старт Белых | 24×2, 13×5, 8×3, 6×5 | Задание |
| Старт Чёрных | 1×2, 12×5, 17×3, 19×5 (зеркало: n → 25 − n) | Задание |
| Ход цвета | Внутри правил используется «собственный номер» n: Белые n = Number, Чёрные n = 25 − Number. Ход d: n → n − d | Единая логика для обоих цветов |
| Ввод с бара | Кубик d вводит шашку на собственный номер 25 − d | Стандарт |
| Кто ходит первым | Задаётся при создании `GameState` (по умолчанию Белые) | Стартовый бросок вне этапа 1 |
| Проход через закрытый пункт | Шаг на d очков запрещён, если любой промежуточный пункт или пункт назначения закрыт (2+ шашек соперника). Вход с бара проверяет только пункт назначения | Задание + `NARDY_RULES.md` («непроходим») |
| Правило большего кубика | Если можно сыграть только один кубик, но возможны оба, обязателен больший | Международные правила, обобщение «максимального использования» |
| «Все 15 шашек в доме» | На баре 0 шашек, на доске вне дома 0 шашек; выброшенные считаются как уже в доме | Нужно для частичного выбрасывания |
| Победа | 15 шашек выброшено | NARDY_RULES |

Открытый вопрос к владельцу: в международных правилах закрытый пункт непроходим только как
пункт назначения (через него можно перепрыгнуть). Реализовано строго по заданию и NARDY_RULES;
вся логика прохода локализована в `ShortRules.IsPathOpen`, замена — правка одного метода.

## 3. Типы

### 3.1 Базовые
- `Enumeration` (abstract): `Id`, `Name`, `ToString`, равенство по типу и `Id`, `GetAll<T>()`,
  `FromId<T>(int)` и `FromName<T>(string)` возвращают `Result<T>` (ненайденное — ожидаемый отказ).
- `PlayerColor`: `White`(1), `Black`(2), `Opponent()`.
- `NardyVariant`: `Short`(1), `Long`(2).
- `GameStatus`: `InProgress`, `FinishedByWin`, `FinishedByResign`.
- `DifficultyLevel`: `Id`, `Name`, `RankKyu` (кю > 0; дан: 1 дан = 0, 5 дан = −4), `NeuralNetworkRequired`,
  `PlayoutBudget`. Уровни: Novice 30 кю, Beginner 20 кю, Intermediate 10 кю, Advanced 5 кю,
  Expert 1 дан, Master 5 дан. Нейросеть требуется для рангов 9 кю и сильнее (AGENTS_NARDY §4).
- `Unit` (readonly record struct), `Result`, `Result<T>` (readonly struct; `default` = неуспех),
  `DomainException` (sealed; только нарушение инварианта).

### 3.2 Значения
- `Point` — readonly record struct: `Index` (0..23), `Number`, `Point.FromNumber(int)` → `Result<Point>`,
  `Point.FromIndex(int)`.
- `Dice` — readonly record struct: `First`, `Second` (1..6), `IsDouble`, `Dice.Of(int,int)` (DomainException при выходе
  за 1..6), `Dice.TryCreate` → `Result<Dice>`, `Dice.Roll(Random)`, `Values()` (дубль — 4 значения).
- `Move` — readonly record struct: `From`, `To`, `Die`, `IsBarEntry`, `IsBearOff`, `IsPass`;
  фабрики `Move.Play(from,to,die)`, `Move.BarEntry(to,die)`, `Move.BearOff(from,die)`, `Move.Pass()`;
  `Move.None` = `default` (хода нет, `IsNone`). Для входа `From`, для выбрасывания `To` равны `default` и не значимы.
- `MoveResult` — readonly record struct: `IsSuccess`, `Move`, `Error`, `Captured`, `TurnCompleted`.

### 3.3 Board
- `sealed class Board : IEquatable<Board>`. Хранилище: `sbyte[28]`: [0..23] пункты (Белые +, Чёрные −),
  [24] бар Белых, [25] бар Чёрных, [26] дом Белых, [27] дом Чёрных (счётчики ≥ 0). Не `int[,]`, массив наружу не отдаётся.
- Чтение: `GetCheckers(Point, PlayerColor)`, `GetOwner(Point)` (`PlayerColor?`), `BarCount(color)`, `HomeCount(color)`,
  `TotalCheckers(color)` (всегда 15 для корректной позиции в игре, допускается меньше в тестовых позициях).
- Построение позиций: `Board.CreateEmpty()`, `WithPoint(Point, color, count)`, `WithBar(color,count)`, `WithHome(color,count)`
  — возвращают новую доску; `count` 0..15, чужие шашки на пункте перезаписываются, иначе `DomainException`.
- Иммутабельный API: `ApplyMove(Move, PlayerColor)` → новая `Board`. Для AI: `Clone()` и `MakeMove(Move, PlayerColor)`
  (мутация на месте, только для владельца клона). Параметр `PlayerColor` добавлен к сигнатуре из AGENTS §3,
  потому что `Move` не хранит цвет, а вход с бара и выбрасывание без цвета неоднозначны.
- `IsLegal(Move, PlayerColor)` → `Result<Unit>`: только механическая корректность (есть шашка-источник, пункт назначения не
  закрыт). Правила варианта — в `IRules`.
- Механика взятия в `MakeMove`: на пункте назначения ровно 1 шашка соперника → она уходит на его бар;
  2+ → `DomainException` (нарушение инварианта: правила не должны были допустить ход).

### 3.4 Правила и генератор
- `IRules`: `Variant`, `MoveGenerator`, `CreateInitialBoard()`, `GetStepMoves(board, player, die)`,
  `ValidateStep(board, player, move)` → `Result<Unit>` (причина отказа на русском), `HasWon(board, player)`.
- `ShortRules` (D-001): правила §4. `LongRules` не создаётся.
- `IMoveGenerator`:
  - `GenerateSequences(Board, PlayerColor, Dice)` — все допустимые полные последовательности (с учётом максимума и большего кубика);
  - `GenerateLegalMoves(Board, PlayerColor, IReadOnlyList<int> remainingDice)` — допустимые первые ходы при остатке кубиков.
- `ShortMoveGenerator` — реализация поиском в глубину.

### 3.5 GameState
Поля: `Board`, `Rules`, `CurrentPlayer`, `Dice` (`Dice?`), `RemainingDice`, `Status`, `Winner`.
Конструкторы: `GameState(IRules rules, PlayerColor firstPlayer)` — начальная позиция; `GameState(IRules, Board, PlayerColor)` —
произвольная позиция (тесты, задачи).
Методы (без исключений на ожидаемых отказах):
- `Roll(Random)` / `Roll(Dice)` → `Result<Dice>`;
- `GetLegalMoves()` → `IReadOnlyList<Move>`;
- `ApplyMove(Move)` → `MoveResult`;
- `Resign(PlayerColor)` → `Result<Unit>`.

Жизненный цикл хода: ожидание броска → ходы → смена игрока. Если после броска легальных ходов нет, игрок обязан сыграть
`Move.Pass()` (принимается только в этом случае). Если легальные ходы кончились после сыгранного хода при неиспользованных
кубиках, ход завершается автоматически (`TurnCompleted = true`). После 15-й выброшенной шашки статус `FinishedByWin`.

## 4. Правила ShortRules

1. Шаг кубика d из собственного номера n: n → n − d. Пункт назначения закрыт, если там 2+ шашек соперника.
2. Бар (приоритет): пока на баре есть шашки, допустим только ввод; вход на `25 − d`; закрытый пункт — вход невозможен.
3. Взятие: на пункте назначения ровно 1 шашка соперника → она на бар соперника.
4. Закрытый пункт: нельзя ходить в него и через него (см. §2).
5. Выбрасывание: только если вне дома и на баре шашек нет. Точный бросок (n = d) выбрасывает с пункта n; если d больше n и
   на старших пунктах дома (n+1..6) своих шашек нет — выбрасывание с n («с большего»).
6. Дубль: 4 хода по значению кубика. Недоиспользование допустимо, если дальше нет легальных ходов.
7. Максимум: выбираются только последовательности максимальной длины; при длине 1 и разных кубиках обязателен больший, если им можно сыграть.
8. Нет легальных ходов — `Move.Pass()`.

## 5. Тесты (xUnit, имена на русском, один тест — одно утверждение)

Позиции из `NARDY_RULES.md` (кроме п.4 — длинные нарды вне этапа): взятие; блокировка; ввод с бара (приоритет);
выбрасывание точное и «с большего»; дубль (4 хода); пропуск хода. Плюс отрицательные сценарии: занятый/закрытый пункт, проход через
закрытый, выбрасывание вне дома, ход при шашках на баре, неверный кубик. Плюс: `Enumeration`, `Point`, `Dice` (seed 12345), `Move`,
`Board` (иммутабельность, Clone, равенство), начальная позиция, `GameState`, `LayerBoundaryTests`, `NamespaceConventionTests`.
Случайность — только `new Random(seed)`. Время не используется.
`n## Приложение: взаимная блокировка при строгом проходе`nПри правиле «закрытый пункт непроходим» (по умолчанию, ShortRules()) случайная игра может зайти в вечный тупик: обе стороны не имеют легальных ходов. Конструктор ShortRules(closedPointBlocksPassage: false) включает международное правило (через закрытый пункт можно перепрыгнуть, остановиться на нём нельзя). Решение по умолчанию остаётся за владельцем проекта.`n
