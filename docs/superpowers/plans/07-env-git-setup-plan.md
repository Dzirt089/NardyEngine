# План 07 — настройка окружения и Git

Правило из `backend.md`, применённое к задаче: стоп-лист §10 —
«правка теста, чтобы он позеленел» (никакие проверки не подгоняются).

## Шаги

- [ ] 1. Проверить наличие Platform-Tools: `where.exe adb`, `Get-ChildItem` по
      стандартным путям (`$env:LOCALAPPDATA\Android\Sdk\platform-tools`,
      `C:\Android`). Если есть — пропустить установку.
- [ ] 2. Установить через `winget install Google.PlatformTools` (или скачивание
      официального zip).
- [ ] 3. Добавить каталог platform-tools в `PATH` (machine или user) через
      `setx` / реестр, для текущего процесса — `$env:PATH`.
- [ ] 4. Проверить: `adb version`, `adb devices`.
- [ ] 5. Убрать `models/*.onnx` из `.gitignore`; переформулировать комментарий.
- [ ] 6. Обновить `models/README.md` (модели теперь в git).
- [ ] 7. `git init`, проверить `git status`.
- [ ] 8. `git add` всех файлов (учёт `.gitignore`), `git commit`.
- [ ] 9. Проверка готовности (вывод команд): `git log --oneline`,
      `git ls-files`, `Get-FileHash` для трёх ONNX, `adb devices`.

## Проверки после завершения

Вывод каждой команды фиксируется в отчёте (verification-before-completion).