# План 5C-android-revert. Возврат Android на net8.0-android34.0

Основание: backend.md §9 (версии только в Directory.Packages.props; пакеты не менялись), D-012 (Android-голова net8.0-android, вне sln), D-015 (отменяется). Решение владельца от 16.12.2026: Desktop и решение на net8.0, Avalonia 11.3.23 совместим с net8.0-android.

## Шаги

- [x] 1. TargetFramework → net8.0-android34.0, комментарий поправлен.
- [x] 2. D-015 помечено [ОТМЕНЕНО] со ссылкой на D-012.
- [x] 3. docs/05-development.md, раздел «Сборка Android»: .NET 8 SDK, нагрузка android, nuget.org; в песочнице не проверяется.
- [x] 4. Desktop не сломан: dotnet build и dotnet test решения (вывод в отчёте).
- [x] 5. Сборка Android у владельца: успешна (см. «Результат»).

## Заметка

Владелец собрал net10.0-android36.0 успешно (2 предупреждения XA0141 про libSkiaSharp 16 КБ). Возврат на net8.0-android требует .NET 8 SDK рядом с SDK 10: на машине сейчас только 10.0.404.

## Дополнение: AndroidManifest.xml

На SDK 8.0.428 с нагрузкой android 34.0.154 сборка у владельца дошла до ошибки XA1018: нет src/Nardy.App.Android/AndroidManifest.xml. Добавлен минимальный манифест (package ru.nardyengine.app, minSdk 23, targetSdk 34, label «Нарды»). Сборка Android после этого — у владельца, в песочнице не выполнялась.

## Дополнение 2: платформа Android SDK

После манифеста сборка у владельца остановилась на XA5207: нет платформы Android SDK API 34 в C:\Program Files (x86)\Android\android-sdk. Это зависимость окружения, а не код; шаг установки записан в docs/05-development.md. Сборка Android не завершена.

## Результат

Сборка Android у владельца 16.12.2026: dotnet build src\Nardy.App.Android -c Release -m:1 на SDK 8.0.428, нагрузка android 34.0.154, Android SDK API 34 — «Сборка успешно завершена», 0 ошибок, 3 предупреждения JAVAC (source/target 8 устарели), 1 мин 37 с. Результат: src\Nardy.App.Android\bin\Release\net8.0-android34.0\Nardy.App.Android.dll. Не проверено: запуск на устройстве или эмуляторе, работа GameScreen под Android, сборка APK/AAB для публикации.
