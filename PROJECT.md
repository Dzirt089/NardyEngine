# PROJECT.md

## Цель
Мобильное приложение «Нарды: короткие и длинные» для подготовки к соревнованиям
и обучения. Офлайн, без серверной части.

## Платформы
Android, iOS (через Avalonia, D-009; MAUI не используется). Desktop (Windows) — первая цель, этап 5A.

## Пакеты (стартовый набор)
- Avalonia UI 11.3.23 (Avalonia, Avalonia.Desktop, Avalonia.Skia, Avalonia.Themes.Fluent); решение D-009
- Avalonia.Android 11.3.23 (только голова src/Nardy.App.Android вне sln; D-012)
- SkiaSharp 2.88.9 (отрисовка доски; версия, которой требует Avalonia.Skia 11.3.23)
- Microsoft.Extensions.DependencyInjection 8.0.1
- Microsoft.Extensions.Logging 8.0.1 (файл журнала — собственный провайдер в голове Desktop, решение D-011)
- Microsoft.Extensions.TimeProvider.Testing (тесты)
- xUnit 2.9.x
- ONNX Runtime — пакет Microsoft.ML.OnnxRuntime 1.23.2 (только в `Nardy.AI.Onnx`; решение D-006)
- Модели коротких нард: wildbg (CC0), файлы models/short-wildbg*.onnx, контракт — docs/superpowers/specs/06-wildbg-contract.md; не в git (models/README.md, D-013)

## Команды
- `dotnet build NardyEngine.sln`
- `dotnet test`
- `./check.ps1` / `./check.sh` — сборка + тесты + проверочные режимы без окна.

## Что не входит в v1
- Онлайн-игра, рейтинги, облачная синхронизация.
- Турнирный куб удвоения (можно добавить позже как отдельный модуль).

## Команды и платформы (5C-finish)
- Проверка: `.\check.ps1` / `./check.sh` (см. docs/05-development.md).
- Платформы: Desktop (Windows/Linux/macOS) — собирается и проверен; Android — каркас вне sln, не собирался (см. D-012); публикация — только CI.
- Общий экран: `Nardy.App/Views/GameScreen` (Desktop и Android).
