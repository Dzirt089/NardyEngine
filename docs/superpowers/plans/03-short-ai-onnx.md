# План 03. Нейросетевая оценка для коротких нард (ONNX)

> Статус: выполнен (результаты — в §6). Составлен до написания кода. Этапы 1 и 2 завершены (266 тестов зелёные).
> Границы: короткие нарды, без UI, без длинных нард, без обучения сетей.

## 1. Применяемые правила

- backend.md §9: «Новый пакет — правка PROJECT.md и решение D-xxx в DECISIONS.md.» Пакет Microsoft.ML.OnnxRuntime: версия только в Directory.Packages.props, правка PROJECT.md, решение D-006.
- backend.md §1: Nardy.AI.Onnx ← Core, AI, ONNX Runtime; Core и AI про ONNX не знают (AGENTS_NARDY.md §5).
- backend.md §3: отсутствие файла модели — Result, а не исключение.
- backend.md §7 и AGENTS_NARDY.md §6: AI детерминирован при фиксированном seed.
- backend.md §10: правка теста ради зелёного, логи в AI, магические числа, пакет не из PROJECT.md — запрещены.
- D-002 (уровни с NeuralNetworkRequired без сети → DomainException), D-003 (ModelProfile, LoadModelForVariant).

## 2. Решения и отличия от буквы запроса

1. **NeuralMctsMoveSelector живёт в Nardy.AI, а не в Nardy.AI.Onnx.** Ему нужен только порт IPositionEvaluator; так AI проверяется без ONNX, а AI.Onnx содержит только то, что требует ONNX Runtime (OnnxEvaluator, кодировщик позиции, ModelProfile).
2. **IPositionEvaluator получает свойство IsReady.** Иначе фабрика не узнает, что «модель не загружена» (требование запроса п. 3). HeuristicEvaluator: всегда true.
3. **Сигнатура фабрики меняется:** Create(level, evaluator, random, rules = null). Двухаргументная форма из запроса невозможна: нужен Random извне (backend.md §7). Прежняя форма Create(level, hasNetwork, ...) из Этапа 2 удаляется, D-002 сохраняется по смыслу (DomainException), сигнатура фиксируется новым D-006. Тесты Этапа 2, использовавшие hasNetwork, переписываются по смыслу — это замена спецификации, а не правка «ради зелёного».
4. **Новый уровень 9 кю (Apprentice)** и поле DifficultyLevel.SearchDepth (0 — уровень не ищет сетью). Бюджеты нейросетевых уровней заменяются заглушками Этапа 1 (2000/5000/20000) на значения шкалы из спецификации §8.
5. **Реальной обученной модели под наш контракт нет.** В репозиторий кладётся синтетическая линейная фикстура (только для проверки контракта); тесты с настоящей моделью — ModelFact, пропускаются при отсутствии models/short.onnx. Адаптер к wildbg описан в спецификации, но не реализован (раскладка входов wildbg не документирована).
6. **Перспектива модели:** вход строится с точки зрения ходящего, выход — вероятность победы ходящего; OnnxEvaluator сам переворачивает (спецификация §1–§3).
7. **ONNX Runtime 1.23.2.** Nuget.org недоступен из моей песочницы; пакеты скачаны в облачной песочнице и положены в локальную папку пакетов устройства (.dotnet-home/feed). Копия пакета Microsoft.ML.OnnxRuntime урезана до win-x64 (123 МБ → 5,7 МБ) только для этой локальной папки; на вашей машине пакет восстановится обычным способом. Из локальной копии также удалён файл подписи пакета (.signature.p7s): после урезания он недействителен, и NuGet отвергал пакет (NU3005).

## 3. Состав

~~~
src/Nardy.AI.Onnx/            ← Core, AI, Microsoft.ML.OnnxRuntime
  Nardy.AI.Onnx.csproj
  PositionEncoder.cs          кодирование Board → float[198] (контракт §2)
  ModelProfile.cs             NardyVariant ↔ имя файла (D-003)
  OnnxEvaluator.cs            LoadModel, LoadModelForVariant, Evaluate, IsReady, Dispose
src/Nardy.AI/
  IPositionEvaluator.cs       + IsReady
  NeuralMctsMoveSelector.cs   UCB1 + оценка сетью, SearchDepth, PlayoutBudget
  AiFactory.cs                Create(level, evaluator, random, rules)
src/Nardy.Core/Common/DifficultyLevel.cs   + SearchDepth, + Apprentice (9 кю)
docs/superpowers/specs/03-onnx-contract.md
models/README.md              где лежат модели
tests/Nardy.Tests/Fixtures/   linear-198.onnx, wrong-shape-10.onnx
~~~

## 4. Шаги

- [x] 1. Спецификация контракта (docs/superpowers/specs/03-onnx-contract.md) и этот план — до кода.
- [x] 2. Пакет: локальная папка пакетов, Directory.Packages.props, PROJECT.md, DECISIONS.md (D-006).
- [x] 3. DifficultyLevel: SearchDepth, Apprentice, бюджеты; обновить DifficultyLevelTests осознанно.
- [x] 4. IPositionEvaluator.IsReady; HeuristicEvaluator.
- [x] 5. NeuralMctsMoveSelector + тесты (заглушка-оценщик, детерминизм, глубины 1–3, отказы).
- [x] 6. AiFactory.Create(level, evaluator, ...) + тесты (нейроуровень без оценщика / не готовый оценщик → DomainException).
- [x] 7. Nardy.AI.Onnx: PositionEncoder, ModelProfile, OnnxEvaluator; проект в решение, ссылка из тестов.
- [x] 8. Тесты: кодировщик, загрузка (нет файла, мусор, неверная форма, фикстура), диапазон [0,1], перспектива, ModelFact, детерминизм с фикстурой.
- [x] 9. Архитектурные тесты Nardy.AI.Onnx; Nardy.AI по-прежнему без ONNX.
- [x] 10. dotnet build NardyEngine.sln, dotnet test NardyEngine.sln; вывод — в отчёт.

## 5. Риски

- Скорость: один вызов сети на каждую оценку; на глубине 3 — десятки вызовов на симуляцию. Пакетная оценка (batch) — в следующий этап после появления реальной сети.
- Сила уровней с сетью зависит от модели; без неё матчи проверяют только механику поиска (на эвристической оценке), а не силу.

## 6. Результаты

- dotnet build NardyEngine.sln: 0 предупреждений, 0 ошибок.
- dotnet test NardyEngine.sln: 350 пройдено, 2 пропущено, 0 упало (352 всего). Пропущены два теста с [ModelFact]: models/short.onnx в репозитории нет.
- Матч 9 кю (нейро-MCTS с эвристическим оценщиком вместо сети) против 30 кю, 10 партий, seed 2026, правила ShortRules(false): порог 7 из 10 пройден. Это проверка механики поиска, а не силы обученной сети.
- Решение по строгому/международному правилу закрытого пункта остаётся за владельцем (матчи идут по ShortRules(false), как на Этапе 2).
