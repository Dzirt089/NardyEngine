# План этапа 22: «Продакшен-инженерия»

Спека: `docs/superpowers/specs/22-production-spec.md`. Решение: D-029. Основание: дорожная карта спеки 17, §2.

## Работы

- [x] A. Красные тесты: `CrashLogTests` (запись, запасной каталог, ограничение числа файлов, ошибка записи не бросает, дублирование ошибок журнала через `CrashLogLogger`), `AppVersionTests`, `FrameMeterTests`, `TutorialTests`, `AccessibilityTests` (чтение XAML-разметок: имя/текст у Button/ComboBox/CheckBox; контраст WCAG AA), `ProductionTests` (подпись Android, джоб Android в release.yml, документ подписи, иконки, материалы магазина), токены `LayoutTests` (версия в «Подробностях», карточка обучения, `Авто` на доске, `FpsMeter` под `#if DEBUG`).
- [x] B. Журнал сбоев: `Services/CrashLog.cs`, `Services/CrashLogLogger.cs`, `Services/CrashLogLog.cs`; подключение в Desktop `Program.cs` (провайдер + `catch` запуска) и Android `MainActivity.cs`.
- [x] C. Версия: корневой `Directory.Build.props` (`VersionPrefix 0.2`, `VersionSuffix preview`), `src/Directory.Build.props` импортирует корневой; `Services/AppVersion.cs`; `MainViewModel.VersionText`; строка `{Binding VersionText}` в `DetailsSheet.axaml`; Android `ApplicationDisplayVersion 0.2` / `ApplicationVersion 2`, манифест `versionName 0.2` / `versionCode 2`.
- [x] D. Подписи: `docs/release-signing.md`; `.github/workflows/release.yml` — джоб `android` (секреты ключа или отладочный ключ с предупреждением); `<packs>` файлов `release.yml` прикладывают APK.
- [x] E. Иконки и магазин: `tools/make-icons.ps1`; `store/icon-512.png`, `store/icon-192.png`, `store/listing.md`; `src/Nardy.App/Assets/nardy.ico` + `AvaloniaResource` + `MainWindow.axaml Icon`; Android `Resources/mipmap-*/ic_launcher.png`, манифест `android:icon` и `android:roundIcon`.
- [x] F. fps: `Controls/FrameMeter.cs`; `BoardView` под `#if DEBUG` передаёт `FrameMeter.Text` в `BoardPainter` (отрисовка в углу доски); `BoardPainter.Paint` — необязательный параметр `debugFps`.
- [x] G. Доступность: `AutomationProperties.Name="Доска"` у доски арены; проверить и починить разметку по тесту доступности; контрастные пары — зелёные.
- [x] H. Обучение: `Services/TutorialStep.cs` (`TutorialSteps.All`, 4 шага), `AppSettings.TutorialSeen`, `ViewModels/MainViewModel.Tutorial.cs` (`IsTutorialOpen`, шаги, команды), карточка `TutorialOverlay` в `GameScreen.axaml`, кнопка «Обучение» в `LobbyView.axaml`, сохранение `TutorialSeen` в `SaveSettings`.
- [x] I. D-029 в `DECISIONS.md`, раздел в `docs/05-development.md`.
- [x] V1. `dotnet build NardyEngine.sln --no-restore -m:1`
- [x] V2. `dotnet test` — `Nardy.App.Tests` и `Nardy.Tests` по отдельности
- [x] V3. `--smoke`, `--render` светлая и тёмная; снимок окна с обучением/версией
- [x] V4. Android Release: сборка, установка на WKUYD22914002755, версия и иконка в `aapt dump badging`, `logcat -b crash` пуст
- [x] V5. Коммит `feat(app): этап 22 — …`, `git log --oneline -3`
