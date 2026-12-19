# План этапа 20: ощущение

Спека: docs/superpowers/specs/20-feel-spec.md. Решение: D-027. Основание: дорожная карта спеки 17, §2.

## Работы

- [x] A. Красные тесты `FeelTests` (29): палитра отделок, скорость анимаций, стиль доски в снимке и настройках, номера пунктов, стрелки соперника и изгибы, сигналы звука и вибрации, синтез WAV.
- [x] B. `Services/BoardStyle.cs`, `BoardStyleOption.cs`, `AnimationSpeed.cs`, `AnimationSpeedOption.cs`, `FeedbackCue.cs`, `FeedbackSounds.cs`, `IGameFeedback.cs`, `NullGameFeedback.cs`.
- [x] C. `ViewModels/MainViewModel.Feel.cs`: свойства и команды шторки, стрелки последнего хода соперника, сигналы по счётчикам `Refresh`, сброс на новую партию; `AppSettings` — `BoardStyle`, `AnimationSpeed`, `HidePointNumbers`, `Mute`, `NoVibration`; внедрение `IGameFeedback` в `MainViewModel`.
- [x] D. `BoardSnapshot` — `OpponentArrows`, `Style`, `Speed`, `ShowPointNumbers`; `BoardPalette.For(dark, style)`; `BoardPainter` — кривые стрелки с изгибами в одном ряду, стрелки соперника, номера пунктов по флагу; `BoardAnimator`/`MotionPacing` — скорость анимаций.
- [x] E. `SettingsSheet.axaml` — четыре раздела: партия, вид, ход, анимация и звук; `AutomationProperties.Name` у контролов.
- [x] F. Платформы: `Desktop/Feedback/WindowsSoundFeedback.cs` (winmm), `Android/Services/AndroidFeedback.cs` (AudioTrack + VibrationEffect), разрешение `VIBRATE` в манифесте; DI в головах Desktop и Android; `AppComposition` — `NullGameFeedback` по умолчанию; `ViewModelFixture` — необязательный `IGameFeedback`.
- [x] G. Спека `20-feel-spec.md`, план `20-feel.md`, D-027 в `DECISIONS.md`, раздел в `docs/05-development.md`.
- [x] H. Починка дубля: в `AppComposition.cs` было четыре одинаковые регистрации `IGameFeedback` — оставлена одна.

## Проверка

- [x] V1. `dotnet build NardyEngine.sln --no-restore -m:1`: 0 ошибок, 0 предупреждений.
- [x] V2. `dotnet test` группами: `Nardy.Tests` — 530 пройдено / 6 пропущено (3 м 29 с); `Nardy.App.Tests` — 476 пройдено (6 с). (Одним вызовом на решении оба проекта идут параллельно, MCTS-тесты насыщают ядра, и тесты с `WaitForPostAsync(60 с)` получают таймаут; поэтому — группами, как и требует план 17 V2.)
- [x] V3. `--smoke` → `SMOKE: OK`; `--render` светлая (`artifacts/stage20-render-light.png`, 267285 байт) и тёмная (`stage20-render-dark.png`, 237544 байт).
- [x] V4. Android Release офлайн-источником: 0 ошибок (7 предупреждений XA4301 — дубли `libonnxruntime.so`); APK подписан проектным ключом `src/Nardy.App.Android/Xamarin/Mono for Android/debug.keystore` (`-p:AndroidKeyStore=true -p:AndroidSigningKeyStore=…`), SHA-256 1818…; `adb install -r` на WKUYD22914002755 — Success; приложение запущено, активность `MainActivity`, `logcat -b crash` пуст.
- [x] V5. Коммит `feat(app): этап 20 — …`, `git log --oneline -3`.

## Риски

- R1. Звук на Desktop идёт через `winmm` (`PlaySoundW`); на виртуальной машине без звукового устройства вызов не должен ронять приложение (исключение логируется).
- R2. Вибрация на Android — только с API 26; на старых версиях она молча пропускается.
- R3. Синтез звуков в коде — без файлов и пакетов, но звук «стука» субъективен; громкость задают системные настройки устройства.
