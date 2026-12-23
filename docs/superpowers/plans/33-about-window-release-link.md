# Этап 33: окно «О программе», обновления и ссылка на релиз — план

**Spec:** `docs/superpowers/specs/33-about-window-release-link-spec.md`

- [x] Шаг 1: `ILinkSharer` и `NullLinkSharer`, `ReleaseLinks`; реализация Desktop (буфер обмена) и Android (`Intent.ActionSend`), регистрация в композиции и головах.
- [x] Шаг 2: `MainViewModel` — `AppScreen.About`, `IsAboutOpen`, `OpenAboutCommand`, команда и статус передачи ссылки; `OpenAbout`/`RefreshNavigation`.
- [x] Шаг 3: `AboutView.axaml(.cs)`; перенос блока «Обновления» из `SettingsSheet.axaml` и карточки «О программе» из `MenuView.axaml`; кнопка «О программе» в меню; подключение вида в `GameScreen.axaml`.
- [x] Шаг 4: тесты (`LayoutTests`, `AccessibilityTests`, `HomeNavigationTests`, `UpdateViewModelTests`, `ViewModelFixture`), запись D-039 в `DECISIONS.md`.
- [ ] Шаг 5: `check.ps1`, коммит, push в `main`, выпуск релиза, проверка ассетов и установка релизного APK на телефон.
