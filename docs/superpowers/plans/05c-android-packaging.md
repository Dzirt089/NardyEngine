# План 5C: Android, проверка, CI, выпуск

Статус: частично (файлы созданы, внешние проверки не выполнены)

- [x] 1. check.ps1 и check.sh в корне (build, test, --smoke, --render).
- [x] 2. CI Linux + Windows: .github/workflows/ci.yml.
- [x] 3. Выпуск по тегу v*: .github/workflows/release.yml (self-contained, 4 RID, --smoke).
- [x] 4. Каркас src/Nardy.App.Android вне sln; D-012; Avalonia.Android в CPM и PROJECT.md.
- [ ] 5. Сборка Android (нужен workload android) — не проверялась.
- [ ] 6. Вынести MainWindow в UserControl и ISingleViewApplicationLifetime для Android — не сделано.
- [ ] 7. Запуск workflows на GitHub и локальный self-contained publish с --smoke — не проверялись.
