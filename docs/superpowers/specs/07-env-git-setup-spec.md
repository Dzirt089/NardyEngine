# Спецификация 07 — настройка окружения и Git

## Цель

1. Установить Android SDK Platform-Tools (инструмент `adb`) и добавить в `PATH`.
2. Инициализировать Git-репозиторий (`git init`) и сделать первичный коммит.
3. Закоммитить модели wildbg (`models/*.onnx`, CC0, ~0,75 МБ каждая, SHA-256 уже
   зафиксированы в `models/README.md`) для воспроизводимости CI и релизов.

## Ограничения и контекст

- Проекта Git пока нет; `git config user.name/email` заданы глобально (`suoza`,
  `suoza089@gmail.com`).
- `winget` v1.30.320 доступен; `choco`/`scoop` не установлены.
- Аппаратно `adb` не найден — требуются Platform-Tools.
- Каталог `.dotnet-home/` в `.gitignore` уже есть — его коммитить нельзя.
- `models/*.onnx` и `bin/`, `obj/`, `.vs/`, `TestResults/`, `*.user` игнорируются.

## Критерии готовности (проверки)

- `adb version` возвращает версию; `adb devices` выполняется без ошибки.
- `.gitignore` больше не исключает `models/*.onnx`.
- `git log --oneline` показывает первичный коммит; `git ls-files` содержит
  три ONNX-файла; SHA-256 моделей совпадает с `models/README.md`.
- `models/README.md` отражает новое решение (модели хранятся в git).