# Этап 27: стрелки соперника и настройки с подсказками — план

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Шаги — чекбоксы (`- [x]`).

**Goal:** включить/выключить показ стрелок хода соперника и сделать настройки аккуратными: у каждого чекбокса кнопка «?» с подробным описанием во всплывающем тексте, ровные строки и карточные секции.

**Architecture:** `AppSettings.HideOpponentArrows` → `MainViewModel.Feel.ShowOpponentArrows` → `BoardSnapshot.OpponentArrows`; `SettingsSheet.axaml` — сетка строк `CheckBox` + `Button.help` с `ToolTip.Tip` и `Flyout`; `Flyout`/`ToolTip` не требуют кода вьюхи.

**Spec:** `docs/superpowers/specs/27-settings-arrows-help-spec.md`

## Global Constraints

- `backend.md` §1: только `Nardy.App` и тесты; `Core`/`AI` не трогать.
- `backend.md` §6: вид не хранит состояние; привязки компилируемые; текст по-русски, без эмодзи.
- `backend.md` §5: XML-доки на русском у публичных свойств.
- Новых пакетов нет; существующие тесты не ослаблять.

## Review Focus

- Старые файлы настроек без `HideOpponentArrows` читаются как `false` (стрелки включены).
- Выключение стрелок действует и для ИИ, и для hot-seat; в сетевой партии стрелок нет всегда.
- Подсказки доступны с клавиатуры/касания (Flyout) и при наведении (ToolTip), у кнопок есть `AutomationProperties.Name`.
- Строки чекбоксов ровные: одинаковая высота, левый край, правая колонка «?».

### Task 1: Модель настройки стрелок

**Files:** `src/Nardy.App/Services/AppSettings.cs`, `src/Nardy.App/ViewModels/MainViewModel.Feel.cs`, `tests/Nardy.App.Tests/FeelTests.cs`, `tests/Nardy.App.Tests/SettingsOpponentArrowsTests.cs`.

- [x] Шаг 1: написать падающие тесты (по умолчанию стрелки включены; выключение очищает `Board.OpponentArrows`; `HideOpponentArrows` сохраняется/читается; старый JSON без поля).
- [x] Шаг 2: добавить `AppSettings.HideOpponentArrows`, `ShowOpponentArrows` в `MainViewModel.Feel.cs` с XML-доками, учёт в `OpponentArrows`, `ApplyFeelSettings`, `WithFeelSettings`.
- [x] Шаг 3: тесты зелёные; commit.

### Task 2: Вид настроек и подсказки

**Files:** `src/Nardy.App/Views/SettingsSheet.axaml`, `tests/Nardy.App.Tests/LayoutTests.cs`, `tests/Nardy.App.Tests/AccessibilityTests.cs` (при необходимости).

- [ ] Шаг 1: тесты разметки: `IsChecked="{Binding ShowOpponentArrows}"`; количество кнопок `Classes="help"` равно количеству `CheckBox`; у каждой кнопки непустые `ToolTip.Tip` и `AutomationProperties.Name="Справка: ..."`.
- [ ] Шаг 2: переписать `SettingsSheet.axaml`: карточные секции, строки чекбоксов `Grid` с колонкой «?», `ToolTip.Tip` и `Flyout` с описаниями.
- [ ] Шаг 3: тесты зелёные; собрать Desktop; живой просмотр в светлой и тёмной теме (по возможности).

### Task 3: Проверка и выпуск

- [ ] Шаг 1: `.\check.ps1 -Incremental` — сборка 0/0, тесты, `SMOKE: OK`, `--render`.
- [ ] Шаг 2: живой Desktop: настройки, подсказки, выключение/включение стрелок; Android Release — вид настроек и Android-сборка.
- [ ] Шаг 3: обновить `DECISIONS.md` (D-034), план, коммит; пуш `main`, CI/Release зелёные.
