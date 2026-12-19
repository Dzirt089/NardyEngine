# Уведомления о третьих сторонах (THIRD-PARTY NOTICES)

Nardy Engine использует следующие сторонние компоненты. Тексты лицензий поставляются с соответствующими
пакетами NuGet и моделями; при распространении бинарных файлов копии лицензий включаются в поставку
(для NuGet-пакетов MIT — включение уведомления об авторских правах в сборку/архивы).

## Продукт — MIT

- Nardy Engine — `LICENSE` (MIT, Copyright (c) 2026 Илья).

## Библиотеки (распространяются вместе с приложением)

| Компонент | Версия | Лицензия | Авторы/источник |
|---|---|---|---|
| Avalonia, Avalonia.Desktop, Avalonia.Android, Avalonia.Skia, Avalonia.Themes.Fluent | 11.3.23 | MIT | Avalonia Contributors — https://github.com/AvaloniaUI/Avalonia |
| SkiaSharp | 2.88.9 | MIT | Microsoft / Xamarin — https://github.com/mono/SkiaSharp |
| Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging | 8.0.1 | MIT | Microsoft — https://github.com/dotnet/runtime |
| Microsoft.ML.OnnxRuntime | 1.23.2 | MIT | Microsoft — https://github.com/microsoft/onnxruntime |

## Инструменты разработки и проверки (в поставку не входят)

| Компонент | Версия | Лицензия |
|---|---|---|
| xunit | 2.9.2 | Apache-2.0 |
| xunit.runner.visualstudio | 2.8.2 | Apache-2.0 |
| Microsoft.NET.Test.Sdk | 17.11.1 | MIT |

## Модели

| Компонент | Лицензия | Источник |
|---|---|---|
| Модели нейросети wildbg (`models/short-wildbg*.onnx`) | CC0 1.0 (общественное достояние) | https://github.com/carsten-wenderdel/wildbg-training, подробности — `models/README.md` |

## Иконка и прочие ресурсы

Иконка приложения и иллюстрации в `store/`, `src/Nardy.App/Assets`, `src/Nardy.App.Android/Resources` созданы
в рамках проекта (`tools/make-icons.ps1`) и распространяются по лицензии MIT вместе с кодом.
