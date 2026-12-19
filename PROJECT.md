# PROJECT.md

## Цель
Мобильное приложение «Нарды: короткие и длинные» для подготовки к соревнованиям
и обучения. Без серверной части: игра идёт офлайн, сеть используется только для
проверки обновлений и партии с другом по Wi-Fi.

## Платформы
Android (голова src/Nardy.App.Android вне sln, D-012), Desktop (Windows) — первая цель, этап 5A; iOS заявлен через Avalonia (D-009), проекта iOS в репозитории пока нет. MAUI не используется.

## Пакеты (стартовый набор)
- Avalonia UI 11.3.23 (Avalonia, Avalonia.Desktop, Avalonia.Skia, Avalonia.Themes.Fluent); решение D-009
- Avalonia.Android 11.3.23 (только голова src/Nardy.App.Android вне sln; D-012)
- SkiaSharp 2.88.9 (отрисовка доски; версия, которой требует Avalonia.Skia 11.3.23)
- Microsoft.Extensions.DependencyInjection 8.0.1
- Microsoft.Extensions.Logging 8.0.1 (файл журнала — собственный провайдер в голове Desktop, решение D-011)
- xUnit 2.9.2, Microsoft.NET.Test.Sdk 17.11.1, xunit.runner.visualstudio 2.8.2 (тесты)
- ONNX Runtime — пакет Microsoft.ML.OnnxRuntime 1.23.2 (только в `Nardy.AI.Onnx`; в Android-голове приходит транзитивно через `ProjectReference`; решения D-006, D-017)
- Модели коротких нард: wildbg (CC0 1.0), файлы models/short-wildbg*.onnx, контракт — docs/superpowers/specs/06-wildbg-contract.md; хранятся в git (models/README.md, D-013 — обновление 16.12.2026)

## Команды
- `dotnet build NardyEngine.sln`
- `dotnet test`
- `./check.ps1` / `./check.sh` — сборка + тесты + проверочные режимы без окна.

## Что не входит в v1
- Онлайн-игра через интернет, рейтинги, облачная синхронизация (локальная партия по Wi-Fi входит).
- Турнирный куб удвоения (можно добавить позже как отдельный модуль).

## Команды и платформы (5C-finish)
- Проверка: `.\check.ps1` / `./check.sh` (см. docs/05-development.md).
- Платформы: Desktop (Windows/Linux/macOS) — собирается и проверен; Android — вне sln, собирается (Debug/Release) и запускается на устройстве (D-012, обновление 16.12.2026); публикация — CI. Android: minSdk 24 (Android 7.0, требование ONNX Runtime, D-017), модели wildbg — ассетами `assets/Models/*.onnx`, ориентация по датчику (портрет и ландшафт, D-018).
- Общий экран: `Nardy.App/Views/GameScreen` (Desktop и Android); панель партии — `Nardy.App/Views/GamePanel` (общая для портрета и широкой раскладки).
