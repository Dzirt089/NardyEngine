# План 5A: Avalonia-оболочка (Desktop)

Статус: выполнен

Примечание: файл плана был случайно перезаписан в конце этапа 5A и восстановлен по отчёту об этапе; формулировки шагов восстановлены, история решений (D-009, D-010) не менялась. Дополнения этапа 5B — в 05b-ui-polish.md.

Цель: минимальный играбельный Desktop UI без Android и упаковки. Решения: D-009, D-010.

- [x] 1. Пакеты и решения: Avalonia, Avalonia.Desktop, Avalonia.Skia, Avalonia.Themes.Fluent 11.3.23; SkiaSharp 2.88.9; M.E.DI и M.E.Logging 8.0.1 в src/Directory.Packages.props; PROJECT.md; D-009, D-010. Без CommunityToolkit.Mvvm, Avalonia.Headless, Moq.
- [x] 2. Проекты Nardy.App (библиотека), Nardy.App.Desktop (WinExe, Program.cs, --smoke, --render), Nardy.App.Tests; sln обновлён.
- [x] 3. ViewModels с ручным INPC; ход ИИ через Task.Run + IUiDispatcher.Post; состояние только в Core.
- [x] 4. LevelChooser: скрывает нейросетевые уровни без готового оценщика, сброс на 10 кю, подписи «N кю»/«N дан».
- [x] 5. AppComposition через DI, внедрение через конструктор; Desktop регистрирует оценщик, если есть models/short.onnx.
- [x] 6. Минимальный BoardView на SkiaSharp (один BoardPainter для окна и PNG).
- [x] 7. Режимы --smoke и --render <path> без окна.
- [x] 8. Тесты: LevelChooser, MainViewModel, архитектурные (App не ссылается на AI.Onnx; Nardy.Tests не ссылается на App).
- [x] 9. Проверка: сборка, тесты, --smoke, --render.

## Результаты

- build: 0 предупреждений, 0 ошибок
- Nardy.Tests: 446 пройдено, 2 пропущено; Nardy.App.Tests: 54 пройдено
- --smoke: SMOKE: OK (exit 0); --render: artifacts\board-5a.png (1100x660)
