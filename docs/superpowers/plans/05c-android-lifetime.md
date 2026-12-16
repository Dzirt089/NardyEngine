# План 05c: Android lifetime и единый вид

Правило (backend.md §6): «Вид не хранит состояние игры и не считает правила. Это делает `Core`.»

Статус: код и проверки Desktop выполнены; запуск на Android не проверен (нет устройства и пакетов в песочнице).

## Находка

- `NardyApplication.axaml.cs` уже содержал обе ветки: `IClassicDesktopStyleApplicationLifetime` (MainWindow) и `ISingleViewApplicationLifetime` (`MainView = new GameScreen`). Файла `App.axaml.cs` в репозитории нет.
- `MainActivity : AvaloniaMainActivity` с `CreateAppBuilder()` — допустимая форма Avalonia 11.
- Дублировалось создание `MainViewModel` в двух головах (Desktop, Android).

## Шаги

- [x] Вынести общий `AppComposition.CreateAppBuilder(IServiceProvider)` (создаёт `MainViewModel` один раз).
- [x] Desktop `Program.cs` и Android `MainActivity.cs` используют общий метод.
- [x] Тесты `LifetimeTests` (обе головы используют фабрику; обе ветки lifetime; Android не в sln; ci.yml содержит Android-джобу).
- [x] ci.yml: отдельная джоба `android` (setup-dotnet 8.0.x, Java 17, workload android, API 34), `continue-on-error` до первого зелёного прогона. release.yml уже на 8.0.x, Android не включает.
- [x] `dotnet build NardyEngine.sln --no-restore -m:1`: 0 ошибок.
- [x] `dotnet test`: Nardy.Tests 515 пройдено/6 пропущено; Nardy.App.Tests 140 пройдено.
- [ ] Локально: `dotnet build src\Nardy.App.Android -c Debug -t:Run -m:1` (устройство или эмулятор, API 34), доска видна как единственный вид.
- [ ] Проверить раскладку GameScreen на телефоне (размеры, касания).
- [ ] Первый зелёный прогон android-джобы в GitHub Actions, затем убрать `continue-on-error`.
