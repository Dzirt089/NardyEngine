# План 01: реализация Nardy.Core (короткие нарды)

> Спецификация: `docs/superpowers/specs/01-short-core-spec.md`. Идём малыми шагами, после каждого — сборка.
> Тест, который не проходит, не правится ради «зелёного» (backend.md §10).

## Шаг 0. Подготовка
- [ ] Прочитать якорные файлы (сделано). Файл «Текстовый документ.txt» не трогаем.
- [ ] Создать этот план и спецификацию (до любых правок кода).

## Шаг 1. Каркас решения
- [ ] `dotnet new sln --format sln -n NardyEngine` (классический .sln, не .slnx).
- [ ] `src/Directory.Build.props`: net8.0, Nullable, ImplicitUsings, TreatWarningsAsErrors, GenerateDocumentationFile, LangVersion 12.0.
- [ ] `src/Directory.Packages.props`: CPM; xunit 2.9.x, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio.
- [ ] `tests/Directory.Build.props` и `tests/Directory.Packages.props` импортируют версии из `src` (иначе они не действуют на папку tests);
      в тестах XML-доки отключены.
- [ ] `Nardy.Core.csproj`, `Nardy.Tests.csproj`; `.gitignore` (bin/obj).
- [ ] Проверка: `dotnet build NardyEngine.sln` на пустых проектах.

## Шаг 2. Инфраструктура Core (файлы в src/Nardy.Core)
- [ ] `Common/Unit.cs`, `Result.cs`, `DomainException.cs`, `Enumeration.cs`.
- [ ] `PlayerColor`, `NardyVariant`, `GameStatus`, `DifficultyLevel`.
- [ ] Тесты: `EnumerationTests`, `ResultTests`, `PlayerColorTests`, `DifficultyLevelTests`.

## Шаг 3. Значения
- [ ] `Point`, `Dice`, `Move`, `MoveResult`.
- [ ] Тесты: `PointTests`, `DiceTests` (seed), `MoveTests`.

## Шаг 4. Board
- [ ] `Board` (sbyte[28]), Clone/MakeMove/ApplyMove/IsLegal/With*, равенство.
- [ ] Тесты: иммутабельность ApplyMove, Clone независим, взятие на уровне механики, DomainException на 2+ соперника.

## Шаг 5. Правила и генератор
- [ ] `IRules`, `IMoveGenerator`, `ShortRules` (старт, шаги, валидация, победа), `ShortMoveGenerator` (DFS, максимум, больший кубик).
- [ ] Тесты `ShortRulesStartTests`, `ShortRulesCaptureTests`, `ShortRulesBlockTests`, `ShortRulesBarTests`,
      `ShortRulesBearOffTests`, `ShortMoveGeneratorTests` (дубль, пропуск, максимум, больший кубик).

## Шаг 6. GameState
- [ ] `GameState`: Roll, GetLegalMoves, ApplyMove, Resign, смена игрока, победа.
- [ ] Тесты `GameStateTests`: отказы без исключений, пропуск, 4 хода дубля, победа, сдача.

## Шаг 7. Архитектурные тесты
- [ ] `LayerBoundaryTests` (сборка Nardy.Core ссылается только на System.*/netstandard/mscorlib; нет Avalonia/Skia/Onnx/Microsoft.Extensions;
      нет ссылок на IO/сеть/БД), `NamespaceConventionTests` (все публичные типы Core — в `Nardy.Core`).

## Шаг 8. Проверка
- [ ] `dotnet build NardyEngine.sln` — 0 предупреждений, 0 ошибок (вывод вставить в отчёт).
- [ ] `dotnet test NardyEngine.sln` — все зелёные (вывод вставить в отчёт).
- [ ] Остановиться; предложить этап 2 (генератор AI-эвристик), не начинать без команды.

## Риски
- TreatWarningsAsErrors + XML-доки: любой недокументированный публичный член ломает сборку.
- Установленный SDK — 10.x, целевая платформа net8.0: нужен рантайм 8 (есть 8.0.34).
- Правило «непроходимого закрытого пункта» строже международных (см. спецификацию, §2).
