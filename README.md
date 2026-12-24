# Nardy Engine — нарды на C# и .NET 8

<p align="center">
  <img src="store/icon-192.png" width="128" alt="Иконка Nardy Engine" />
</p>

Короткие и длинные нарды против компьютера для Windows, Linux, macOS и Android. Написан на C# 12 / .NET 8,
интерфейс — на Avalonia 11, доска рисуется SkiaSharp. Соперник — от случайных ходов и эвристики до нейросети
wildbg (ONNX Runtime). Игра идёт офлайн; сеть нужна только для проверки обновлений и партии с другом по Wi-Fi.
Аккаунт, реклама и покупки не используются.

## Возможности

- **Короткие и длинные нарды** с полным набором правил: бар, выброс, «больше пяти шашек в пункте — проход запрещён»,
  обязательное использование обеих костей, розыгрыш первого хода.
- **Девять уровней соперника** — от «Без разряда / Новичок» до «КМС / Гроссмейстер»: случайные ходы, эвристика,
  MCTS и нейро-MCTS; уровни подобраны по калибровочным матчам. Для длинных нард различие старших нейроуровней
  подтверждено частично — подробности и ограничения в `docs/08-known-issues.md`.
- **Наставник**: «Подсказка» показывает лучший ход стрелками, после «Закончить ход» — оценка хода и разбор ошибок.
- **Ощущение игры**: три отделки доски, скорость анимаций, номера пунктов, стрелки соперника, звук и вибрация,
  светлая и тёмная темы.
- **Десктоп и мобильные**: на широком экране — журнал ходов и перетаскивание шашек, окно помнит размер и положение;
  на Android — портрет и ландшафт по датчику.
- **Прогресс**: итоги партии с графиком пипсов и удачей кубиков, история партий, счёт против уровня.
- **Первое знакомство**: обучение из 4 шагов при первом запуске, в лобби — кнопка «Обучение».
- **Главный экран**: одно общее окно с выбором «Короткие нарды с ИИ», «Длинные нарды с ИИ», «Обучение нардам»,
  «Партия с другом» (на одном устройстве или по Wi-Fi между устройствами в одной сети) и «Меню» (настройки, «О программе», выход).
- **Обновления**: тихая проверка при запуске и ручная проверка в настройках; на Windows установщик скачивается
  и запускается, на Android — APK, на Linux/macOS открывается папка со скачанным файлом.
- **Иконка на всех платформах**: `.ico` для exe/окна и установщика Windows, adaptive-иконка Android, `.icns` в `.app`
  для macOS, PNG и ярлык `.desktop` для Linux.

## Скриншоты

Скриншоты этапа 22 лежат в `artifacts/` (папка не входит в git, снимки делаются при проверке сборки):

| Файл | Что видно |
|---|---|
| `artifacts/stage22-tutorial.png` | Обучение при первом запуске |
| `artifacts/stage22-desktop-lobby.png` | Лобби Desktop |
| `artifacts/stage22-details-version.png` | Шторка «Подробности» с версией |
| `artifacts/stage22-android-game.png` | Партия на Android (портрет) |
| `artifacts/stage22-android-landscape.png` | Партия на Android (ландшафт, журнал ходов) |

## Требования

- .NET SDK 8.0.428+ (`global.json`, roll-forward на feature-версии).
- Для Android: workload `dotnet workload install android`, JDK 17, Android SDK API 34 (miniSdk 24).
- Для ключевых опций Android: `tools/make-icons.ps1` требует Windows PowerShell 5.1.

## Сборка и запуск

```powershell
dotnet build NardyEngine.sln --no-restore -m:1
dotnet run --project src\Nardy.App.Desktop
```

Проверочные режимы Desktop без окна:

```powershell
src\Nardy.App.Desktop\bin\Debug\net8.0\Nardy.App.Desktop.exe --smoke
src\Nardy.App.Desktop\bin\Debug\net8.0\Nardy.App.Desktop.exe --render artifacts\board.png
```

Полная проверка: `.\check.ps1` (Windows PowerShell) или `./check.sh` (Linux/macOS) — сборка, тесты по проектам,
`--smoke` и `--render`.

Установщик Windows (`.exe`) собирается в релизном workflow (шаг «Установщик (Windows)») и прикладывается к каждому
релизу как `NardyEngine-Setup-<тег>.exe`. Локально нужен Inno Setup 6 (`ISCC.exe`):

```powershell
dotnet publish src\Nardy.App.Desktop -c Release -r win-x64 --self-contained true -m:1 -o publish\win-x64
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" "/DMyVersion=0.2.0" "/DMySuffix=-v0.2.0" `
  "/DSourceDir=$PWD\publish\win-x64" "/DModelsDir=$PWD\publish\win-x64\models" installer\nardy.iss
```

Android (проект не входит в `NardyEngine.sln`):

```powershell
$env:ANDROID_HOME = "$env:LOCALAPPDATA\Android\Sdk"
dotnet build src\Nardy.App.Android -c Release -m:1
```

Модели `models/*.onnx` (wildbg, CC0 1.0) хранятся в git; для нейроуровней в Android-APK нужны
`src\Nardy.App.Android\NativeLibs\arm64-v8a|armeabi-v7a\libonnxruntime.so` — в git их нет, CI и `--smoke` Desktop
восстанавливают их из полного пакета `Microsoft.ML.OnnxRuntime` (инструкция в `docs/05-development.md` и D-026).

## Структура

| Путь | Назначение |
|---|---|
| `src/Nardy.Core` | доска, ходы, правила, кубики, подсчёт очков, `GameState` |
| `src/Nardy.AI` | выбор хода: эвристики, MCTS, оценка позиции |
| `src/Nardy.AI.Onnx` | нейросетевые оценщики (ONNX Runtime) |
| `src/Nardy.App` | Avalonia: виды, модели представления, сервисы, обучение, доска SkiaSharp |
| `src/Nardy.App.Desktop` | голова Desktop (Windows/Linux/macOS) |
| `src/Nardy.App.Android` | голова Android |
| `tests/Nardy.Tests`, `tests/Nardy.App.Tests` | xUnit-тесты Core/AI и App |
| `models/` | модели wildbg (CC0 1.0) |
| `tools/`, `store/` | иконки (`make-icons.ps1`), материалы для магазинов |
| `docs/` | спеки, планы, `docs/05-development.md`, `docs/release-signing.md`, `docs/release-checklist.md`, `docs/08-known-issues.md` |
| `DECISIONS.md` | принятые решения D-001…D-041 |

## Релизы и CI/CD

- **CI** (`.github/workflows/ci.yml`): каждый push в `main` и pull request — сборка, тесты, `--smoke`, `--render`
  на Ubuntu и Windows; отдельно — сборка Android Release.
- **Release** (`.github/workflows/release.yml`): каждый push/слияние в `main` выпускает следующий стабильный
  релиз `vX.Y.Z` — patch увеличивается от последнего стабильного тега (например, `v0.2.0` → `v0.2.1`); превью-релизов
  нет, тег создаёт сам workflow, а ручной `workflow_dispatch` может задать версию `X.Y.Z`. Перед сборкой job `verify`
  прогоняет `check.sh --restore` с `NARDY_STRENGTH=1`; без зелёных тестов релиз не собирается. В GitHub Release
  (метка Latest) прикладываются архивы Desktop (win-x64, linux-x64, osx-arm64, osx-x64), установщик Windows
  `NardyEngine-Setup-<тег>.exe` (Inno Setup 6, с моделями внутри), подписанный Android APK, `update.json`,
  GPG-подписи `.asc` всех файлов, `SHA256SUMS.txt` с подписью и публичный ключ. Канал `latest/update.json`
  обновляется каждым стабильным релизом.
  Порядок выпуска — `docs/release-checklist.md`, ограничения — `docs/08-known-issues.md`,
  подписи — `docs/release-signing.md` и `docs/05-development.md`.

## Подпись релизов и ключи

- **Android:** релизный APK подписывается только постоянным ключом из секретов (`ANDROID_KEYSTORE_BASE64`,
  `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`); без них релизная сборка падает.
  Workflow проверяет `apksigner`, закреплённый SHA-256 сертификата, `versionName`/`versionCode` через `aapt2`
  и состав APK. Локальная Release-сборка без секретов использует проектный отладочный ключ из `.gitignore`
  и не предназначена для распространения.
- **Windows:** `Nardy.App.Desktop.exe` и установщик подписываются Authenticode самоподписанным сертификатом
  (секреты `WINDOWS_CERT_PFX_BASE64`, `WINDOWS_CERT_PASSWORD`; публичный сертификат —
  `packaging/windows/nardy-codesign.cer`, штамп времени DigiCert). Workflow проверяет сертификат и штамп времени;
  SmartScreen предупреждает о неизвестном издателе, пока сертификат не установлен в доверенные. Переход на
  сертификат УЦ или SignPath Foundation (как в DnsManager) описан в `docs/release-signing.md`.
- **macOS:** `.app` подписывается ad-hoc (`codesign --sign -`) и проверяется `codesign --verify --deep --strict`;
  без Apple Developer ID нотаризации нет, Gatekeeper предупредит при первом запуске.
- **Linux и все ассеты:** detached-подписи GPG `.asc` (включая `update.json`) и подписанный `SHA256SUMS.txt`;
  публичный ключ — `packaging/nardy-release-key.asc`, секреты — `GPG_PRIVATE_KEY`, `GPG_PASSPHRASE`.
- Ключи и пароли в git не хранятся (закрытые форматы добавлены в `.gitignore`). Резервные копии лежат рядом
  с папкой проекта вне репозитория (`D:\Harness\Work\NardyEngine-keys\`) — создание и ротация описаны в
  `docs/release-signing.md`.

## Wi-Fi-игра и брандмауэр Windows

Устройства должны быть в одной сети Wi-Fi. На Windows при первом создании комнаты разрешите приложению доступ
в частной сети (или добавьте правило для `Nardy.App.Desktop.exe` от администратора). Если этого не сделать,
Android увидит комнату по UDP, но TCP-подключение завершится таймаутом; подробнее — `docs/release-signing.md`.

## Лицензия

Код распространяется по лицензии MIT — см. `LICENSE` (Copyright (c) 2026 Илья). Лицензии библиотек и моделей —
в `THIRD-PARTY-NOTICES.md`.
