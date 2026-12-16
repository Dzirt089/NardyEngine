# План 5C-android-fix. Сборка Android на SDK 10

Основание: backend.md §6 (вид без логики, общий GameScreen), §9 (версии только в Directory.Packages.props, новых пакетов нет); D-012 (Android-голова вне sln).

## Причина

Локальная сборка dotnet build src/Nardy.App.Android -c Release -m:1 падала с ошибками NETSDK1202 (нагрузка net8.0-android не поддерживается SDK 10.0.404) и NETSDK1135 (SupportedOSPlatformVersion 23 выше TargetPlatformVersion 21.0 — следствие того же). Установлена только нагрузка android 36.1 для net10. Вывод ошибок в запросе владельца не пришёл (осталась заглушка), ошибки воспроизведены на устройстве.

## Решение (выбор владельца)

Перевести Android-голову на net10.0-android36.0. Desktop и общие проекты остаются на net8.0. Изменён только src/Nardy.App.Android/Nardy.App.Android.csproj (TargetFramework и комментарий). Пакеты и версии не менялись. Android-проект по-прежнему не входит в NardyEngine.sln.

## Шаги

- [x] 1. TargetFramework → net10.0-android36.0.
- [x] 2. Запись в DECISIONS.md (D-015) и docs/05-development.md.
- [ ] 3. dotnet build src/Nardy.App.Android -c Release -m:1 — НЕ проверено: офлайн restore падает с NU1101 (нет HarfBuzzSharp.NativeAssets.Android и прочих Android-пакетов в локальной ленте). Проверять у владельца с доступом к nuget.org.
- [x] 4. Desktop не сломан: сборка решения и тесты (вывод в отчёте).
