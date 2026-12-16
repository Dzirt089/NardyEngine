# План 5C-finish

- [x] GameScreen (UserControl) вынесен из MainWindow; Desktop использует его; NardyApplication поддерживает ISingleViewApplicationLifetime
- [x] Android MainActivity использует тот же GameScreen (код написан)
- [x] check.ps1/check.sh: флаги, без лишних пересборок; причина «таймаута» — лимит инструмента 120 с
- [x] SolutionLayoutTests (4), App.Tests 136 пройдено
- [x] build --no-restore -m:1 --no-incremental: 0 предупреждений, 0 ошибок (Debug)
- [x] Nardy.Tests 446 пройдено, 2 пропущено; --smoke и --render OK (через check.ps1 -SkipTests)
- [x] docs/05-development.md, PROJECT.md обновлены
- [ ] Android build — НЕ проверено (NETSDK1202/1135 на SDK 10, нет Avalonia.Android офлайн)
- [x] Release build / publish — проверено 16.12: dotnet publish -c Release -m:1 проходит (прежний «тихий» отказ был из-за отсутствия -m:1)
- [ ] Полный check.ps1 одним запуском (~3 мин > лимит инструмента); check.ps1 -SkipTests прошёл (exit 0), тесты прогнаны отдельно
- [ ] ci.yml/release.yml не запускались
