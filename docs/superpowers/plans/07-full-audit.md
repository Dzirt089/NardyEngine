# 07 — Полный независимый аудит NardyEngine

**Статус:** в работе
**Дата:** 16.12.2026
**Цель:** проверить, что заявленное в 5 этапах реально есть, собирается, проходит тесты и работает на телефоне; найти дефекты; исправить мелкие; доложить честно.
**Отчёт:** `docs/superpowers/reports/2026-12-16-full-audit.md`

## Часть 0. Подготовка окружения

- [ ] 0.1. Проверить `git config user.name` / `user.email`.
- [ ] 0.2. Установить/проверить ADB, добавить в пользовательский PATH, зафиксировать serial устройства (`device`).
- [ ] 0.3. Проверить `.gitignore`, `NuGet.Config` (нет машинных путей), модели wildbg в git, удалить пустой `Текстовый документ.txt`, проверить отсутствие `ScratchWildbg.cs` и временных файлов.
- [ ] 0.4. `git init -b main`, `git add .`, проверить `git status --short`, первый коммит `chore: initial NardyEngine import (Core, AI, ONNX wildbg, Avalonia, Android head)`, `git log --oneline -1`.

## Часть 1. План аудита и базовые команды

- [x] 1.1. Создать `docs/superpowers/plans/07-full-audit.md`.
- [ ] 1.2. `dotnet --list-sdks`, `--list-runtimes` (кратко), `workload list`; `dotnet build NardyEngine.sln --no-incremental -m:1` (0 warnings / 0 errors); `dotnet test NardyEngine.sln -m:1`; сверить с заявленным (Nardy.Tests 515 passed / 6 skipped; Nardy.App.Tests 140 passed).
- [ ] 1.3. Выписать все пропущенные тесты (имя, причина, ожидаемо ли).

## Часть 2. Аудит по слоям

- [ ] 2.1. Инфраструктура: sln, Directory.Build.props, Directory.Packages.props, tests/Directory.*.props, global.json, .gitignore, NuGet.Config; запрещённые пакеты; сверка PROJECT.md ↔ csproj ↔ CPM; новые пакеты с D-xxx.
- [ ] 2.2. Nardy.Core: типы, Board (sbyte[28], иммутабельность, Clone/MakeMove), ShortRules (флаг closedPointBlocksPassage, строгий по умолчанию, App — false D-010), правила коротких/длинных (D-008), GameState, тесты, grep-проверки Core.
- [ ] 2.3. Nardy.AI: ссылки, IPositionEvaluator, селекторы, AiFactory, MCTS (UCB1, 24 хода, детерминизм), таблица уровней, тесты, границы слоёв.
- [ ] 2.4. Nardy.AI.Onnx: ссылки/пакеты, OnnxEvaluator (контракт 03), Wildbg-энкодер/оценщик (контракт 06), модельные профили, models/ и SHA-256, тесты, grep (нет ONNX Runtime в Core/AI).
- [ ] 2.5. Nardy.App и головы: проекты и ссылки, пакеты, AppComposition, NardyApplication.axaml.cs (Classic/SingleView), GameScreen/MainWindow, MainViewModel, LevelChooser и подсказки, BoardPainter/BoardView/BoardLayout, SettingsStore, логи, диагностика --smoke/--render, тесты App, Android csproj/manifest/MainActivity.
- [ ] 2.6. Документы и процессы: DECISIONS (номера, D-015 отменено → D-012 и т.п.), NARDY_RULES, 05-development, PROJECT, specs/plans с разделами «Результат», check.ps1/check.sh, ci.yml/release.yml, grep-свип по стоп-листу, битые ссылки в доках.

## Часть 3. Проверка Desktop

- [ ] 3.1. Полный `check.ps1` (с `-Restore` при необходимости), вывод.
- [ ] 3.2. `--smoke`, `--render artifacts\audit-board-light.png`, тёмная тема (если есть флаг), проверить PNG и описать.
- [ ] 3.3. `--smoke` без моделей (временная папка без `models/`), ожидается скрытие нейроуровней.
- [ ] 3.4. `dotnet publish ... -c Release -r win-x64 --self-contained -o artifacts\publish-win`, запуск `--smoke`.

## Часть 4. Проверка Android на телефоне

- [ ] 4.1. `adb devices` → `device`, serial.
- [ ] 4.2. `dotnet build src\Nardy.App.Android -c Debug -t:Run -m:1`.
- [ ] 4.3. При запуске: скриншот, описание, тапы, поворот.
- [ ] 4.4. При падении/чёрном экране: logcat, гипотеза, исправление по TDD (если тестируемо), повтор.
- [ ] 4.5. Release APK: `dotnet publish ... -p:AndroidPackageFormat=apk`.
- [ ] 4.6. Зафиксировать, что не проверено.

## Часть 5. Сводный отчёт

- [ ] 5.1. Создать `docs/superpowers/reports/2026-12-16-full-audit.md`.
- [ ] 5.2. Заполнить «Результат» в этом плане.
- [ ] 5.3. Дефекты: планы исправлений, TDD, build+test, отдельные коммиты.
- [ ] 5.4. Финальный коммит отчёта/плана/исправлений, `git log --oneline -5`.

---

## Исправления

(заполняется по ходу аудита)

---

## Результат

(заполняется после аудита)
