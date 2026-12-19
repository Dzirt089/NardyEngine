# Спека 22: «Продакшен-инженерия» — журнал сбоев, версия, подписи, иконки, fps, доступность, обучение

Дата: 19.12.2026. Основание: дорожная карта спеки 17 (§2, строка «22 | Продакшен-инженерия»), поручение владельца «продолжай автономно все этапы: 19, 20, 21, 22» (19.12.2026, 09:49). Решение: D-029.

## 1. Цель

Довести приложение до состояния, в котором его можно отдать пользователям и собрать в CI: сбой не теряется, версия видна, сборки подписаны и повторяемы, есть иконки и материалы для магазинов, измеритель fps, базовые требования доступности и короткое обучение при первом запуске. Правила, сила ИИ, подписи D-019 и слои `Core`, `AI`, `Problems`, `AI.Onnx` не меняются.

## 2. Локальный журнал сбоев

1. `Services/CrashLog.cs` — чистый класс, пути не знает: принимает `IReadOnlyList<string> directories`, `TimeProvider`, пишет файл `crash-ГГГГММДД.log` в первый доступный каталог (основной — каталог данных приложения; запасные — `%LOCALAPPDATA%\NardyEngine` на Desktop, `files` на Android, системный временный каталог). Строка: `2026-12-19 12:00:00.000 [уровень] категория: сообщение` + трассировка, если есть. Хранит не больше `MaxFiles = 14` последних файлов (старые удаляются). Ошибки записи молчат (есть `LastError`), сами не бросают.
2. `Services/CrashLogLogger.cs` — `ILoggerProvider` с фильтром `LogLevel.Error` и выше: каждое сообщение ошибки/критической важности дублируется в `CrashLog`; `IsEnabled`/`Write` не бросают.
3. Подключение: Desktop `Program.cs` добавляет `CrashLogLogger` и в `catch` запуска приложения (ошибка, которую пользователь не видит) пишет через тот же `CrashLog`; Android `MainActivity.CreateAppBuilder` добавляет `CrashLogLogger`, каталоги — `FilesDir` и кэш. Существующий `FileLoggerProvider` (дневной `nardy-ГГГГММДД.log`) остаётся.

## 3. Версия в «Подробностях»

1. Единый файл `Directory.Build.props` в корне: `VersionPrefix = 0.2`, `VersionSuffix = preview` → `ProductVersion = 0.2-preview`. Оба `Directory.Build.props` (корневой и `src/`) наследуются (в `src/` — `Import Project="..\Directory.Build.props"`); `Version` задаётся один раз в корне и виден всем проектам: Desktop-сборка получает `AssemblyInformationalVersion`, Android — `ApplicationDisplayVersion` = `0.2` и `ApplicationVersion` = `2` (число растёт на каждом этапе релиза; для 0.2 — 2).
2. `Services/AppVersion.cs`: `Display` читает `AssemblyInformationalVersionAttribute` входной сборки App; если атрибут пуст или с метаданными сборки (`+коммит`) — берётся `Assembly.GetName().Version`; пустой/null → «неизвестно». Формат строки — `AppVersion.Text` = `Версия 0.2-preview`.
3. `MainViewModel.VersionText` (только чтение) и `DetailsSheet.axaml` — строка `{Binding VersionText}` внизу шторки «Подробности».

## 4. Подписанные сборки

1. `docs/release-signing.md`: как подписывать Android (проектный `debug.keystore` для локальных/тестовых сборок; постоянный релизный ключ — через переменные окружения/секреты `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`; как перегнать ключ в base64; чек-лист ротации). Ключи в git не попадают.
2. `.github/workflows/release.yml`: добавляется джоб `android` (setup-java 17, setup-dotnet 8, `dotnet workload install android`), сборка `src/Nardy.App.Android -c Release -m:1`; если секреты заданы — ключ восстанавливается из `ANDROID_KEYSTORE_BASE64` и подставляется в `-p:AndroidKeyStore=true -p:AndroidSigningKeyStore=… -p:AndroidSigningKeyAlias=… -p:AndroidSigningKeyPass=… -p:AndroidSigningStorePass=…`; без секретов собирается отладочным ключом и это явно пишется в аннотации шага. APK прикладывается к релизу (`files: dist/*.zip` + `Android/**/*.apk`).
3. `check.ps1`/`check.sh` и `ci.yml` не меняются (Android там отдельной джобой).

## 5. Иконки и материалы для магазинов

1. `tools/make-icons.ps1` (System.Drawing, без новых пакетов) рисует иконку «доска с шашками» и сохраняет: `store/icon-512.png`, `store/icon-192.png`, `src/Nardy.App/Assets/nardy.ico` (PNG-256 внутри ICO), Android-иконки `src/Nardy.App.Android/Resources/mipmap-mdpi/ic_launcher.png` (48), `hdpi` (72), `xhdpi` (96), `xxhdpi` (144), `xxxhdpi` (192).
2. Иконка регистрируется: Desktop `Program.cs` — `builder.With(new Win32PlatformOptions { ... })` + `Icon` окна в `MainWindow.axaml` через `Icon="avares://Nardy.App/Assets/nardy.ico"`; `Nardy.App.csproj` — `<AvaloniaResource Include="Assets/nardy.ico" />`; Android — `AndroidManifest.xml`: `android:icon="@mipmap/ic_launcher"`, `android:roundIcon="@mipmap/ic_launcher_round"` (то же изображение) и `android:label="Нарды"`.
3. Материалы магазинов: `store/listing.md` — название «Нарды: короткие и длинные», краткое (80 знаков) и полное описание на русском, ключевые слова, категория, возрастной рейтинг 0+, список скриншотов из `artifacts/` (filename + подпись), политика конфиденциальности (данные не собираются, сеть не используется).
4. `docs/05-development.md` — как пересобрать иконки.

## 6. Измеритель fps в отладке

1. `Controls/FrameMeter.cs` — чистый класс: `Record(double seconds)` вызывается на каждый кадр анимации из `BoardView.OnTimerTick` (время — `TimeProvider`); хранит окно 60 последних кадров, `Fps` — среднее по окну, `Text` — «60 fps»; `Reset()` сбрасывает. Своих часов и `Stopwatch` нет.
2. Показ — только в отладочной сборке: `BoardView` под `#if DEBUG` передаёт в `BoardPainter.Paint` строку `FpsMeter.Text` и рисует её в левом верхнем углу доски; в Release-сборке строка не передаётся. Плашка не участвует в разметке и вводе.
3. Тесты `FrameMeterTests` (`FixedTimeProvider` из тестов): пустой метр — 0; 60 кадров по 1/60 с — ~60 fps; `Reset` обнуляет; текст содержит «fps».

## 7. Проверка доступности

1. `AutomationProperties.Name` у всех интерактивных контролов арены, лобби, шторок и обучения (кнопки, `ComboBox`, `CheckBox`, `ItemsControl` журнала). Проверяется тестом `LayoutTests`: для каждой XAML-разметки лобби/арены/шторок каждый `Button`/`ComboBox`/`CheckBox` имеет либо `Content` (текст), либо `AutomationProperties.Name`.
2. Контраст: ключевые пары текст/фон (`AppPrimaryTextBrush` на `AppWindowBackgroundBrush`, `AppAccentTextBrush` на `AppAccentBrush`, `AppMutedTextBrush` на `AppWindowBackgroundBrush`) в светлой и тёмной теме — не ниже 4,5:1 (WCAG AA для обычного текста). Тест `AccessibilityTests.Контраст_текста_не_ниже_AA` считает относительную яркость по формулам WCAG и проверяет 6 пар; при нарушении — имя пары в сообщении.
3. Размер цели: кнопки-иконки арены и лобби — не меньше 48×48 dp (`Classes="icon"` уже 48; проверка `LayoutTests` по `MinWidth/MinHeight` стиля `Button.icon`). Кнопки действий — `MinHeight` 48 dp.
4. Тексты кнопок остаются как в D-019; ничего не переименовывается.

## 8. Обучение при первом запуске

1. `Services/TutorialStep.cs` — чистая модель (без UI): `Title`, `Body`, `IllustrationKey`; список `TutorialSteps.All` из 4 шагов: «Цель игры» (шашки домой, пипсы), «Как ходить» (кубики, кольца, кнопка «Закончить ход», перетаскивание), «Соперник и уровни» (нейро, подсказка наставника, оценка хода), «Всё под рукой» (настройки: доска, скорость, звук; журнал ходов; сохранение окна).
2. `Services/AppSettings` — поле `TutorialSeen` (false по умолчанию; старые файлы читаются как «не показано»). `MainViewModel`: `IsTutorialOpen`, `TutorialStepIndex`, `TutorialStep` (текущий шаг), `TutorialTitle`, `TutorialBody`, `TutorialCounterText` («Шаг 2 из 4»), `IsLastTutorialStep`, команды `NextTutorialCommand`, `PrevTutorialCommand`, `CloseTutorialCommand`, `TutorialCommand` (открыть из лобби «Обучение»).
3. При запуске приложения: если `TutorialSeen == false` и открыто лобби — показывается затемнённая панель обучения поверх лобби (`TutorialOverlay` в `GameScreen.axaml`); «Начать»/«Пропустить»/закрытие ставят `TutorialSeen = true` и сохраняют. В лобби кнопка «Обучение» всегда открывает обучение заново. В лобби при показе обучения кнопка «Играть» остаётся под затемнением (не нажимается до закрытия).
4. Тесты `TutorialTests`: 4 шага, тексты не пусты; первый запуск — обучение открыто; после закрытия — сохранено и при следующем запуске обучение не открывается; «Назад»/«Далее» ходят по шагам и не выходят за границы; кнопка в лобби открывает заново; у каждого шага есть заголовок и тело.

## 9. Ограничения

- `Core`, `AI`, `Problems`, `AI.Onnx` не меняются; пакеты не добавляются; секреты и ключи в git не добавляются.
- Время — через `TimeProvider`; логи — `[LoggerMessage]`; цвета — `BoardPalette`/`ThemeBrushes`; значения WCAG — константы.
- TDD: сначала красные тесты (`CrashLogTests`, `AppVersionTests`, `FrameMeterTests`, `AccessibilityTests`, `TutorialTests`, токены `LayoutTests`), затем код; старые тесты не подгоняются.

## 10. Проверка

1. Сборка решения без ошибок и предупреждений; `Nardy.App.Tests` и `Nardy.Tests` по отдельности зелёные.
2. `--smoke` — `SMOKE: OK`; `--render` светлая и тёмная; `--fps` — плашка FPS на окне Desktop.
3. Desktop: версия в «Подробностях» («Версия 0.2-preview»), обучение при первом запуске (снимок), иконка окна, `crash-*.log` при искусственной ошибке; снимок окна.
4. Android: Release APK собран и установлен на WKUYD22914002755 (иконка, версия 0.2 в настройках Android), `logcat -b crash` пуст; aapt dump badging — label «Нарды» и иконка.
5. CI: YAML разобран (структурная проверка тестом `SolutionLayoutTests` — наличие джоба `android`, секретов по именам, отсутствие ключей в репозитории).
