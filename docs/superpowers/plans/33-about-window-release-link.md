# Этап 33: окно «О программе», обновления и ссылка на релиз — план

**Spec:** `docs/superpowers/specs/33-about-window-release-link-spec.md`

- [x] Шаг 1: `ILinkSharer` и `NullLinkSharer`, `ReleaseLinks`; реализация Desktop (буфер обмена) и Android (`Intent.ActionSend`), регистрация в композиции и головах.
- [x] Шаг 2: `MainViewModel` — `AppScreen.About`, `IsAboutOpen`, `OpenAboutCommand`, команда и статус передачи ссылки; `OpenAbout`/`RefreshNavigation`.
- [x] Шаг 3: `AboutView.axaml(.cs)`; перенос блока «Обновления» из `SettingsSheet.axaml` и карточки «О программе» из `MenuView.axaml`; кнопка «О программе» в меню; подключение вида в `GameScreen.axaml`.
- [x] Шаг 4: тесты (`LayoutTests`, `AccessibilityTests`, `HomeNavigationTests`, `UpdateViewModelTests`, `ViewModelFixture`), запись D-039 в `DECISIONS.md`.
- [x] Шаг 5: `check.ps1`, коммит, push в `main`, выпуск релиза, проверка ассетов и установка релизного APK на телефон.

**Результат.** `check.ps1 -Incremental`: сборка 0 предупреждений/0 ошибок, `Nardy.Tests` 546/552 (6 skip), `Nardy.App.Tests` 714/714, `SMOKE: OK`, `RENDER: OK` (1100×660). CI зелёный. Release-workflow: первый запуск упал на проверке состава APK из-за `echo | grep -q` + `pipefail` (SIGPIPE) — исправлено here-string в `release.yml` (`d8e9e38`), затем macOS-раннеры дважды отменялись по нехватке capacity GitHub; после `rerun --failed` `v0.2-preview.24` опубликован (все джобы success). SHA-256 APK совпал с `SHA256SUMS.txt`. На телефон (`WKUYD22914002755`) debug удалён, установлен `NardyEngine-v0.2-preview.24-android.apk` (`versionCode 24`, `versionName 0.2.24`), в приложении проверены меню → «О программе», полная кнопка «Проверить обновления» и окно «Поделиться ссылкой».

**Ссылки.** Релиз: https://github.com/Dzirt089/NardyEngine/releases/tag/v0.2-preview.24 · CI: https://github.com/Dzirt089/NardyEngine/actions/runs/51424289160 · Release: https://github.com/Dzirt089/NardyEngine/actions/runs/51424289190
