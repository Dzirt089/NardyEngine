# Разработка и проверка

## Команды

Из корня репозитория:

```
dotnet build NardyEngine.sln --no-restore -m:1 --no-incremental
dotnet test NardyEngine.sln --no-restore -m:1
Nardy.App.Desktop --smoke
Nardy.App.Desktop --render artifacts/board-5b.png [--dark]
```

- `--smoke` проверяет сборку и партию без окна; код возврата 0 и строка `SMOKE: OK` — успех.
- `--render <путь> [--dark]` рисует доску в PNG тем же `BoardPainter`, что и окно, и перечитывает файл, проверяя размер.
- Нейросетевые тесты wildbg (`models/short-wildbg*.onnx`) выполняются при наличии файлов моделей (хранятся в git, `models/README.md`); 2 теста контракта 03 на `models/short.onnx` пропускаются, пока файла нет (это зафиксировано в `docs/08-known-issues.md`); `WildbgStrengthTests` требуют `NARDY_STRENGTH=1` и обязательно выполняются в релизном job `verify`.

## Где что лежит

- Настройки: `%APPDATA%\NardyEngine\settings.json` (вариант, уровень, цвет человека, тема). Нет файла или он повреждён — берутся значения по умолчанию, в журнал пишется запись (D-011).
- Журнал: `%APPDATA%\NardyEngine\logs\nardy-ГГГГММДД.log`. Логи пишут только App и голова Desktop; в Core и AI логов нет.
- Модель: `models/short-wildbg-contact.onnx` + `short-wildbg-race.onnx` (или одна `short-wildbg.onnx`) для коротких нард и `models/long.onnx` для длинных; поиск папки `models` — вверх от сборки. Запасной вариант для коротких — `short.onnx` по контракту 03. Без короткой модели нейросетевые уровни (от «КМС / Сильный любитель» и выше) скрыты, в окне показана подсказка «Уровни от «КМС / Сильный любитель» и выше требуют файл models/short-wildbg.onnx в папке models.»; без длинной модели длинные нарды остаются на эвристических уровнях. Подписи уровней — «разряд ЕВСК (ориентир) / описание» (D-019), сила нейроуровней откалибрована отчётом `docs/superpowers/reports/calibration-2026-12-19-neural.md` (D-033).
- Обновления: манифест `https://github.com/Dzirt089/NardyEngine/releases/download/latest/update.json` (собирается `tools/make-update-manifest.py` в release workflow и подписывается GPG; `latest` обновляется только стабильными релизами). Проверка при запуске тихая, ручная — в шторке настроек; установка на Windows/Android через платформенный установщик, на Linux/macOS открывается папка со скачанным файлом. Ограничения — `docs/08-known-issues.md`.
- Wi-Fi-партия: экран «Игра по Wi-Fi» из лобби «Партии с другом»; обнаружение комнат — UDP 47825, ходы — TCP 47820 (или свободный порт). Android требует `MulticastLock` и разрешения Wi-Fi (заданы в `MainActivity`/`AndroidManifest.xml`).

## Цвет человека

Цвет выбирается до новой партии и применяется при «Новая партия». Белые всегда ходят первыми, поэтому при игре Чёрными первый ход делает ИИ.

## Ограничение отмены хода

«Отменить» возвращает только к началу собственного хода человека (все его шаги в этом ходу). Нельзя отменить ходы ИИ и прошлые ходы: `GameState` не хранит историю для отката, и по правилу backend.md §6 вид не хранит состояние игры сам.

## Полная проверка (5C-finish)

```powershell
.\check.ps1 [-Restore] [-Incremental] [-SkipTests] [-SkipRender]
```
```bash
./check.sh [--restore] [--incremental] [--skip-tests] [--skip-render]
```

По умолчанию: `dotnet build NardyEngine.sln --no-restore -m:1 --no-incremental`, затем `dotnet test --no-restore -m:1`, затем `--smoke` и `--render` Desktop. Флаги пропускают соответствующие шаги. Ориентир по времени: сборка 25–60 с, Nardy.Tests ≈ 85 с, Nardy.App.Tests ≈ 1 с, всего ≈ 3 мин. Прежний «таймаут» скрипта был ограничением инструмента запуска в 120 с, а не ошибкой скрипта.

## Публикация

```
dotnet publish src/Nardy.App.Desktop -c Release -r <rid> --self-contained true -m:1 -o publish/<rid>
publish/<rid>/Nardy.App.Desktop --smoke
```
Проверено 16.12.2026: `dotnet publish -c Release -m:1` проходит (win-x64, self-contained); прежний «тихий» отказ был из-за отсутствия `-m:1` (см. `05c-finish.md`). Публикацию также проверяет CI (.github/workflows/release.yml).

## Установщик Windows (этап 24)

В каждом релизе на Windows вместе с zip-архивами выкладывается `NardyEngine-Setup-<тег>.exe` (Inno Setup 6,
`installer/nardy.iss`). Внутрь входят вся публикация `win-x64` и модели `models/*.onnx`; установка идёт в профиль
пользователя без запроса UAC, создаются ярлыки и деинсталлятор. Сборка в CI — шаг «Установщик (Windows)» в
`.github/workflows/release.yml` (Inno Setup ставится только на агент сборки через `choco install innosetup`).

Локально (нужен Inno Setup 6):

```powershell
dotnet publish src\Nardy.App.Desktop -c Release -r win-x64 --self-contained true -m:1 -o publish\win-x64
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "/DMyVersion=0.2-preview" "/DMySuffix=-v0.2-preview" `
  "/DSourceDir=$PWD\publish\win-x64" "/DModelsDir=$PWD\publish\win-x64\models" installer\nardy.iss
```

Результат — `dist-installer\NardyEngine-Setup-<суффикс>.exe` (папка в `.gitignore`). Установщик проверяют скачиванием
из GitHub Release, установкой, запуском установленного `Nardy.App.Desktop.exe --smoke` и удалением установки.

## Android

Проект `src/Nardy.App.Android` не входит в NardyEngine.sln. Общий экран — `Nardy.App/Views/GameScreen.axaml` (его же использует Desktop MainWindow). Сборка проверена 16.12.2026 (SDK 8.0.428, workload android 34.0.154, API 34): `dotnet build src/Nardy.App.Android -c Release -m:1`; для запуска на устройстве нужна тема AppCompat для `MainActivity` (задана 16.12.2026). Подробности — ниже.

## Важно: параллельная сборка

Все команды dotnet build/test/restore/publish запускать с -m:1: при параллельной сборке MSBuild в этой среде падает молча (код 1, «Ошибок: 0»). Для restore без сети: -p:NuGetAudit=false --source .dotnet-home\feed.

## Диагностика силы сети

Тесты WildbgStrengthTests (сеть против эвристической оценки на одинаковом поиске) идут около трёх минут и по умолчанию пропускаются. Запуск: задать NARDY_STRENGTH=1 и выполнить dotnet test tests/Nardy.Tests --no-restore -m:1 --filter WildbgStrength (по одному тесту за вызов, если у инструмента лимит 120 с). Результаты — docs/superpowers/plans/06c-wildbg-strength.md.

## Сборка Android

Цель — net8.0-android34.0 (D-012; D-015 отменено). Нужны: .NET 8 SDK (на машине с одним SDK 10 нагрузка net8.0-android не поддерживается — NETSDK1202; поставьте SDK 8 и при необходимости закрепите его через global.json), нагрузка android (dotnet workload install android) и доступ к nuget.org. Команда: dotnet build src/Nardy.App.Android -c Release -m:1. Сборка проверена локально 16.12.2026 (SDK 8.0.428, workload android 34.0.154, API 34). Проект в NardyEngine.sln не входит.

Порядок на чистой машине: 1) .NET 8 SDK рядом с SDK 10 и global.json в корне (SDK 8.0.428, rollForward latestFeature); 2) dotnet workload install android; 3) файл src/Nardy.App.Android/AndroidManifest.xml (лежит в репозитории; без него ошибка XA1018); 4) платформа Android SDK API 34: dotnet build src/Nardy.App.Android -t:InstallAndroidDependencies -f net8.0-android34.0 -p:AndroidSdkDirectory=<папка SDK> -p:AcceptAndroidSDKLicenses=True (без неё ошибка XA5207; папка Visual Studio по умолчанию C:\Program Files (x86)\Android\android-sdk может требовать запуска от администратора, либо укажите свою папку и передавайте тот же -p:AndroidSdkDirectory в сборку); 5) dotnet build src/Nardy.App.Android -c Release -m:1.

## Запуск Android-головы

Общая сборка `AppBuilder` — `AppComposition.CreateAppBuilder`; Desktop и Android используют её. Запуск на устройстве или эмуляторе (API 34): `dotnet build src\Nardy.App.Android -c Debug -t:Run -m:1`. В CI Android собирается отдельной джобой `android` в ci.yml (вне NardyEngine.sln). План: docs/superpowers/plans/05c-android-lifetime.md; запуск на реальном устройстве и исправление темы AppCompat — docs/superpowers/plans/05d-device-run.md (16.12.2026).

Экран во время партии не гаснет: `MainActivity` ставит `WindowManagerFlags.KeepScreenOn` (план `docs/superpowers/plans/09-keep-screen-on.md`). Проверка на устройстве: `adb shell dumpsys window | findstr /i "KEEP_SCREEN_ON"` или `adb shell dumpsys power | findstr /i "mWakefulness"` (ожидается `KEEP_SCREEN_ON` в атрибутах окна и `mWakefulness=Awake`; полезно при временном таймауте экрана 30 с).

## Проверка анимаций и 3D (этап 15)

Desktop:

```powershell
dotnet build NardyEngine.sln --no-restore -m:1
dotnet test NardyEngine.sln --no-restore -m:1
src\Nardy.App.Desktop\bin\Debug\net8.0\Nardy.App.Desktop.exe --smoke
src\Nardy.App.Desktop\bin\Debug\net8.0\Nardy.App.Desktop.exe --render artifacts\ui3-desktop-light.png
src\Nardy.App.Desktop\bin\Debug\net8.0\Nardy.App.Desktop.exe --render artifacts\ui3-desktop-dark.png --dark
```

Android (телефон, портрет и ландшафт): бросок человека ≈ 1.0 с, бросок соперника ≈ 0.9 с после «Соперник думает…», затем полёт шашек.

```powershell
$env:ANDROID_HOME = "C:\Program Files (x86)\Android\android-sdk"; $env:ANDROID_SDK_ROOT = $env:ANDROID_HOME
dotnet build src\Nardy.App.Android -c Release -m:1
$adb = "C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe"
& $adb -s WKUYD22914002755 install -r src\Nardy.App.Android\bin\Release\net8.0-android34.0\ru.nardyengine.app-Signed.apk
& $adb -s WKUYD22914002755 shell screenrecord --time-limit 10 /sdcard/ui3-roll.mp4   # нажать «Бросить кубики» во время записи
& $adb -s WKUYD22914002755 pull /sdcard/ui3-roll.mp4 artifacts\ui3-roll.mp4
& $adb -s WKUYD22914002755 shell dumpsys gfxinfo ru.nardyengine.app framestats   # доля janky frames во время броска
& $adb -s WKUYD22914002755 logcat -d -s AndroidRuntime:E | Select-String FATAL       # пусто — нет падений
```

«Уменьшить анимации» (меню ☰ или «Настройки партии») отключает бросок, полёты, появление карточек и плавную смену фона кнопок; значение хранится в settings.json (`ReduceMotion`).
## Лобби, арена и темп ходов (этап 16)

Приложение открывается лобби: вариант, уровень, цвет, тема, «Играть». На арене доска на весь экран, сверху плашки «Вы» и «Соперник», внизу (на широком экране — справа внизу) плавающая панель с одной главной кнопкой; настройки и подробности — шторки по иконкам справа вверху. Кубики бросаются кнопкой или тапом по доске.

Темп (`MotionPacing`): шашка человека летит 0,38 с, соперника 0,65 с; после посадки кубиков соперника пауза 0,45 с, между его шагами 0,28 с. Что проверить на устройстве: после «Соперник думает…» кубики соперника видны, затем каждая шашка соперника заметно перелетает по одной. «Уменьшить анимации» теперь в шторке «Настройки».

Проверено 18.12.2026: Desktop — `--smoke`, `--render` светлая и тёмная, снимки окна (лобби, арена, шторки), тап по доске до броска; `WKUYD22914002755` — Release APK установлен, арена в портрете 360×796 dp и ландшафте 796×360 dp, ход человека и ответ ИИ с «Соперник думает…», шторка «Настройки» справа, `logcat -b crash` пуст. `dumpsys gfxinfo` на Huawei отдаёт 0 кадров — fps не измерялся. В портрете на 360 dp заголовок плашки соперника обрезается («Сопе…»): чип разряда не помещается рядом; на широкой раскладке помещается.

## Ход как у профи и розыгрыш первого хода (этап 17)

Ход начинается сам: кубики бросаются автоматически, над доской подсказка («Ваш ход: выберите шашку», «Выберите, куда пойти», «Ход сделан: «Закончить ход» или «Отмена хода»»), шашки, которыми можно ходить, обведены кольцом. Шашку можно перевести на сумму кубиков одним тапом. Сыгранный ход уходит сопернику только по «Закончить ход»; до этого «Отмена хода» возвращает начало хода. Ручной бросок — в шторке «Настройки». Партия начинается розыгрышем: каждый бросает по кости, больше — ходит первым этими числами (D-023); выключается там же.

Горячие клавиши на десктопе: Пробел или Enter — главная кнопка, Ctrl+Z или Backspace — «Отмена хода», Esc — закрыть шторку.

Что проверить на устройстве: при старте строка «Розыгрыш первого хода…», ход одной шашкой на сумму кубиков, «Закончить ход», бросок соперника только после посадки шашки человека.


## Наставник (этап 18)

Пока вы выбираете ход, в панели действий есть кнопка «Подсказка»: наставник перебирает все варианты оставшейся части хода и показывает лучший синими стрелками на доске и строкой «Подсказка: …». Любой шаг, отмена хода или новая партия стрелки убирают. После «Закончить ход» появляется оценка: «Отлично», «Хорошо», «Неточность» или «Ошибка» (для двух последних — «Лучше: …»). Журнал неточностей и ошибок и счётчик подсказок — в шторке «Подробности» и на карточке итога. Оценщик — нейросеть, если модель загружена, иначе эвристика (D-025).

Строка в панели действий больше не повторяет пилюлю над доской («Выберите шашку.», «Соперник думает…»).

Сборка Android без сети: локальный источник пакетов .dotnet-home/offline-feed/feed (D-024).

Что проверить на устройстве: кнопка «Подсказка» видна только в свой ход после броска, стрелки читаются на светлой и тёмной теме, оценка хода появляется после «Закончить ход».

## Итоги и прогресс (этап 19)

Карточка итога показывает график «Пипсы по ходам» (вы и соперник) и строку удачи кубиков: сколько очков выбросили вы и соперник. Каждая законченная партия записывается в историю (`history.json` рядом с `settings.json`, 200 последних). В лобби под уровнем соперника — «Против этого соперника: побед W из N», ниже кнопки «Играть» — «Последние партии» (D-026).

Android: нейроуровни теперь доступны и на телефоне — в APK вложен `libonnxruntime.so` для arm64-v8a и armeabi-v7a из `src/Nardy.App.Android/NativeLibs` (не в git; как восстановить — D-026). Без этой папки сборка проходит, но уровни от КМС скрыты.

Что проверить на устройстве: в лобби строка «Модель wildbg загружена», после партии — график и строка кубиков на карточке итога, затем в лобби — счёт против уровня и строка в «Последних партиях».

## Ощущение (этап 20)

В шторке «Настройки» четыре раздела: «Партия», «Вид» (цвет, тема, «Доска» — Дерево / Сукно / Тёмное дерево, «Номера пунктов»), «Ход» (автобросок, розыгрыш первого хода), «Анимация и звук» (скорость Медленно / Обычно / Быстро, «Уменьшить анимации», «Звук», «Вибрация»). Отделка меняет поле, пункты и рамку доски, окно и панели остаются от темы. Скорость анимаций масштабирует полёты и паузы соперника (×1,5, ×1,0, ×0,55); «Уменьшить анимации» по-прежнему показывает всё сразу.

После хода соперника на доске видны его стрелки (кривые; стрелки в один ряд изгибаются по-разному). Звук синтезируется в коде (D-027): Desktop — winmm, Android — AudioTrack и VibrationEffect; переключатели звука и вибрации видны только на платформах, которые это умеют. Сигналы: бросок кубиков, шаг, сбитие, победа/поражение.

Что проверить на устройстве: переключение отделок и скорости в шторке, выключение номеров пунктов, стрелки соперника после его хода, звук и вибрацию на Android (переключатели «Звук» и «Вибрация» видны).

## Десктоп-про (этап 21)

На широком экране в правой полосе над плавающей панелью действий — карточка «Ходы» с журналом партии: одна строка на ход стороны («1. Белые: 24/18 (6), 13/8 (5)»), строки переносятся; на узком экране журнал скрыт. В портрете состав панели действий прежний.

Шашку можно перетаскивать мышью: нажмите на выбранную шашку (кольцо) и отпустите над целевым пунктом; при сдвиге больше 8 dp шашка поднимается под курсором. Логика хода та же, что у клика.

Окно Desktop запоминает положение, размер и максимизацию в window.json рядом с settings.json (спека 21, §4). Окно вне экрана прижимается к рабочей области, слишком маленькое поднимается до минимума 860×560.

Проверено 19.12.2026: Desktop — журнал в широкой раскладке (UIA: «Ходы», «1. Белые: 24/18 (6), 13/8 (5)», «2. Чёрные: 12/18 (6), 18/19 (1)»), перетаскивание мышью 24→18 и 13→8 (пипсы 167→161→156), окно открылось в сохранённых 80,60,1280×800 и сохранило положение при закрытии; WKUYD22914002755 — APK установлен и запущен, logcat -b crash пуст.

## Продакшен-инженерия (этап 22, D-029)

**Версия.** Единый источник — корневой `Directory.Build.props` (`VersionPrefix 0.2.12`, без суффикса, этапы 29, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47); `src/Directory.Build.props` и `tests/Directory.Build.props` импортируют его. `AppVersion.Display` = «Версия 0.2.12», строка показывается внизу шторки «Подробности»; Android defaults `ApplicationDisplayVersion 0.2.12` / `ApplicationVersion 2` (в CI переопределяются версией из запуска).

**Журнал сбоев.** `CrashLog` пишет `crash-ГГГГММДД.log` в первый доступный каталог (Desktop: `%APPDATA%\NardyEngine`, `%LOCALAPPDATA%\NardyEngine`, временный; Android: `FilesDir`, кэш), хранит 14 последних файлов, ошибки записи не бросает. `CrashLogLogger` дублирует в него всё, что писалось в журнал с уровнем Error и выше; дневной `logs\nardy-ГГГГММДД.log` остаётся.

**Подпись Android.** Локальная Release-сборка подписывается проектным отладочным ключом `src/Nardy.App.Android/Xamarin/Mono for Android/debug.keystore` (папка в `.gitignore`, ключ там был создан на этапе 19–20); если ключа нет — сборка идёт без проектной подписи. Постоянный ключ и секреты CI (`ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`), команды `keytool`/`apksigner` и чек-лист ротации — `docs/release-signing.md`. Джоб `android` в `.github/workflows/release.yml` прикладывает APK к релизу.

**Иконки и магазин.** Пересобрать иконки: `powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-icons.ps1` — скрипт рисует `store/icon-512.png`, `store/icon-192.png`, `src/Nardy.App/Assets/nardy.ico` (PNG внутри ICO, 16–256) и `src/Nardy.App.Android/Resources/mipmap-{mdpi,hdpi,xhdpi,xxhdpi,xxxhdpi}/ic_launcher.png` и `ic_launcher_round.png`. Иконка окна Desktop — `Icon="avares://Nardy.App/Assets/nardy.ico"` в `MainWindow.axaml`; Android — `android:icon` и `android:roundIcon` в `AndroidManifest.xml`. Материалы для магазинов — `store/listing.md`.

**Fps в отладке.** `Controls/FrameMeter` (окно 60 кадров) получает время из `TimeProvider` в `BoardView.OnTimerTick`; только в `DEBUG`-сборке `BoardView` передаёт строку «60 fps» в `BoardPainter.Paint(..., debugFps)` — плашка рисуется в левом верхнем углу доски и не участвует в разметке и вводе. В Release строка не передаётся.

**Доступность.** У интерактивных контролов арены, лобби и шторок — `AutomationProperties.Name` или текст `Content`, доска арены называется «Доска». Контраст пар «основной/второстепенный текст на фоне окна» и «текст на акценте» в светлой и тёмной теме — не ниже 4,5:1 (WCAG AA); проверяется `AccessibilityTests`.

**Обучение.** При первом запуске (`TutorialSeen == false` в `settings.json`) поверх лобби открывается карточка `TutorialOverlay`: 4 шага («Шаг 1 из 4»), «Назад», «Далее», «Понятно», «Пропустить». Закрытие ставит `TutorialSeen = true` и сохраняет настройки; в лобби кнопка «Обучение» открывает обучение заново с первого шага.

Проверено 19.12.2026: `dotnet build NardyEngine.sln --no-restore -m:1` — 0 ошибок, 0 предупреждений; `Nardy.App.Tests` 547/547, `Nardy.Tests` 530 пройдено + 6 пропущено; `--smoke` — `SMOKE: OK`; `--render` светлая и тёмная. Desktop (чистый профиль): при первом запуске — обучение «Шаг 1 из 4» с «Далее»/«Пропустить», после «Пропустить» в `settings.json` `TutorialSeen: true` и лобби с кнопкой «Обучение»; в отладке на доске плашка «51 fps»; в «Подробностях» — «Версия 0.2-preview»; снимки `artifacts/stage22-tutorial.png`, `stage22-desktop-lobby.png`, `stage22-details-version.png`. Android Release офлайн-источником: 0 ошибок, 7 предупреждений XA4301; подпись проектным ключом (SHA-256 18183f59…), `aapt dump badging` — label «Нарды», versionCode 2 / versionName 0.2, иконки `mipmap-*`; `adb install -r` на WKUYD22914002755 — Success, при первом запуске обучение поверх лобби, `logcat -b crash` пуст; снимки `artifacts/stage22-android-{tutorial,lobby,game,landscape}.png`.

## Публикация на GitHub, релизы из main и ключ Android (этап 23, D-030)

**Репозиторий.** <https://github.com/Dzirt089/NardyEngine> (public), remote `origin`, ветка `main`. `Initial commit` GitHub (LICENSE MIT «Copyright (c) 2026 Илья», README) влит в локальную историю. В git не хранятся `Xamarin/`, `NativeLibs/`, `artifacts/`, `.dotnet-home/` и любые ключи/пароли.

**Как выпускается версия (этапы 29, 35).** Каждый push или слияние в `main` запускает `.github/workflows/release.yml` и выпускает следующий стабильный патч; превью-релизов больше нет:
- job `version` для push в `main` находит в `origin` последний стабильный тег `vX.Y.Z` и увеличивает patch (`v0.2.0` → `0.2.1`), тег `vX.Y.(Z+1)` создаёт job `release`; ручной `workflow_dispatch` принимает только стабильную версию `X.Y.Z`; для Android — `versionName = X.Y.Z` и `versionCode = GITHUB_RUN_NUMBER` (SemVer и `versionCode` растут монотонно вместе, поэтому Android-установщик принимает обновление поверх предыдущей сборки, включая старые preview);
- job `verify` (Ubuntu, `check.sh --restore`, `NARDY_STRENGTH=1`) прогоняет сборку, тесты, `--smoke`, `--render`; `publish`, `android`, `release` без него не стартуют;
- `publish` собирает self-contained архивы Desktop (`win-x64`, `linux-x64`, `osx-arm64`, `osx-x64`) с `-p:Version=<версия>`, подписывает exe и установщик Windows и гоняет `--smoke` (на macOS — только `osx-x64` на `macos-15-intel`; `osx-arm64` — кросс-сборка без `--smoke`); проверяет сертификат и штамп времени Authenticode;
- `android` без всех четырёх секретов падает (отладочный ключ в релизе запрещён), восстанавливает `libonnxruntime.so` из полного `Microsoft.ML.OnnxRuntime`, собирает Release с постоянным ключом и проверяет APK: `apksigner`, закреплённый SHA-256 `015fe306…b0aa`, `aapt2` `versionName`/`versionCode`, 4 модели и `libonnxruntime.so` для двух ABI;
- `release` формирует `update.json`, подписывает GPG все `NardyEngine-*`, `SHA256SUMS.txt` и `update.json`, создаёт стабильный GitHub Release с `--latest` и обновляет `latest/update.json` (плавающий релиз `latest` создаётся с `--prerelease`, чтобы не занимать метку Latest). Порядок — `docs/release-checklist.md`, ограничения — `docs/08-known-issues.md`.

**CI.** `.github/workflows/ci.yml`: push в `main` и pull request — `check.ps1`/`check.sh` на Windows/Ubuntu (сборка, тесты по проектам, `--smoke`, `--render`), отдельный Android-job с тем же восстановлением `NativeLibs` и без `continue-on-error`. Тесты в `check.ps1`/`check.sh` запускаются по проектам отдельно (`Nardy.Tests`, `Nardy.App.Tests`), чтобы не ловить гонку таймаута 60 с при запуске по решению.

**Ключ Android.** Постоянный ключ PKCS12 `nardy-release.jks` (alias `nardy-release`, RSA 2048, 10 000 дней) сгенерирован 19.12.2026; SHA-256 `015FE30682A0E146548921C1128EED519295308C4EABAB9FCA8DABABE7D2B0AA`. Резервная копия — рядом с папкой проекта, вне репозитория: `D:\Harness\Work\NardyEngine-keys\` (`nardy-release.jks`, `nardy-release.jks.b64`, `credentials.txt`, `README.txt`), доступ NTFS — только текущий пользователь, SYSTEM, администраторы. Секреты GitHub: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`. Проверка отпечатка — `apksigner verify --print-certs` (сверяется с `credentials.txt`). Старые сборки на телефонах подписаны отладочным ключом — перед установкой релизного APK их нужно удалить.

**Стабилизация тестов под CI (этап 23).** `OpeningRollTests` создавал 200 фикстур с уровнем по умолчанию `Intermediate` (MCTS 800) и запускал сотни фоновых MCTS-задач — на 2-ядерном Linux-раннере они забивали CPU и давали таймауты 60 с в других тестах; фикстура переведена на уровень «Новичок». `ViewModelFixture` по умолчанию ставит `TutorialSeen = true` (обучение проверяет `TutorialTests` с явным `tutorialSeen: false`), и `WindowPlacementStore.Save` пробным открытием проверяет занятость файла (на Unix `rename` не замечает `flock`). После этого App-тесты на эмуляции 2 ядер проходят 548/548 за ~3 с.

Проверено 19.12.2026: CI и Release по коммиту `827a78c` зелёные; GitHub Release `v0.2-preview.3` содержит `NardyEngine-v0.2-preview.3-{win-x64,linux-x64,osx-arm64,osx-x64}.zip` и `NardyEngine-v0.2-preview.3-android.apk`; APK подписан ключом `01:5F:E3:…:B0:AA`, `aapt dump badging` — `versionName 0.2.3`, `versionCode 3`, label «Нарды»; Desktop-архив — `ProductVersion 0.2-preview.3+827a78c…` (AppVersion показывает «Версия 0.2-preview.3»).

**Проверка установки релиза (вечер 19.12.2026).** Скачан `v0.2-preview.4` и установлен на Desktop, телефон `WKUYD22914002755` и планшет `GYGYD23C25207390` — нашли два дефекта релизной сборки, оба исправлены в `60e25bc` (выпуск `v0.2-preview.5`): 1) в Desktop-архив не попадали `models/*.onnx` — добавлен `Content` с `CopyToPublishDirectory` в `Nardy.App.Desktop.csproj`; 2) на Linux NuGet для `android-arm64` откатывался по RID к `linux-arm64` и клал в APK десктопную `libonnxruntime.so` (18 693 384 байта, с `libonnxruntime_providers_shared.so`) вместо Android-овской из AAR (19 347 616 байт) — в `Nardy.App.Android.csproj` добавлен `<PackageReference Include="Microsoft.ML.OnnxRuntime" ExcludeAssets="native" />`, Android-библиотеки дают AAR-таргет пакета и `NativeLibs`. Проверено на `v0.2-preview.5`: Desktop-архив содержит `models/` (3 модели), `--smoke` — `Модель коротких нард загружена… из models`, `SMOKE: OK`, окно — «Модель wildbg загружена: доступны нейро-уровни», в «Подробностях» «Версия 0.2-preview.5», плашки fps нет; APK `versionCode 5`/`versionName 0.2.5`, `lib/arm64-v8a/libonnxruntime.so` 19 347 616 байт (хэш AAR), установлен на телефон и планшет, на обоих «Модель wildbg загружена: доступны нейро-уровни», в списке уровней есть «КМС / Сильный любитель»…«КМС / Гроссмейстер», партия стартует, ход ИИ проходит, `logcat -b crash` пуст. Старые debug-сборки на устройствах удалены перед установкой релизного APK (подписи не совпадают).
