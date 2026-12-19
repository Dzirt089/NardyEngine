# Этап 26: обновления, иконки, чистое лобби, Wi-Fi-игра и калибровка — план

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans (или subagent-driven-development). Шаги — чекбоксы (`- [x]`).

**Goal:** добавить проверку обновлений при запуске и из настроек, нормальную иконку на всех платформах, убрать технические пояснения у выбора сложности, LAN-игру по Wi-Fi и откалибровать нейроуровни для Short и Long.

**Architecture:** `Nardy.App/Services/Updates` (манифест, проверка, загрузка, `IUpdateInstaller` в головах), `Nardy.App/Services/Network` (TCP-фреймы, UDP-обнаружение, хост/клиент, снимки состояния), `MainViewModel.Updates.cs`/`MainViewModel.Network*.cs`, общие виды; `tools/make-icons.ps1` и `tools/make-update-manifest.py`; калибровка в `Nardy.AI`/`Core` и `tests/Nardy.Bench`.

**Tech Stack:** C# 12 / .NET 8, Avalonia 11, `System.Net.Sockets`/`HttpClient`, System.Text.Json, SkiaSharp/System.Drawing для генерации иконок, xUnit, Python stdlib для манифеста.

**Spec:** `docs/superpowers/specs/26-updates-icons-lan-calibration-spec.md`

## Global Constraints

- `backend.md` §1: слои `Core ← AI ← Problems ← App`; `AI.Onnx` отдельно; головы ссылаются на App/AI.Onnx; Core/AI без сети/IO/UI/логов.
- Ошибки — `Result`/`Result<T>` (сеть, манифест, установка, LAN); `DomainException` только нарушение инварианта; тексты ошибок по-русски.
- Время — `TimeProvider`; случайность инжектирована; ожидания с `CancellationToken`; никаких новых NuGet-пакетов.
- XAML-привязки компилируемые (`x:DataType`), тексты интерфейса на русском, без эмодзи; публичные API с XML-доками.
- Тесты xUnit на русском; существующие проверки не ослаблять, менять только под изменившиеся требования; TDD.
- Не трогать секреты; модель/бинарники иконок генерируются из скрипта в репозитории; релиз — через CI.

## Review Focus

- Автопроверка обновлений не должна показывать ошибку при отсутствии сети и не должна дублироваться/спамить баннером; ручная проверка в настройках показывает понятный статус.
- Манифест обновлений должен содержать корректный SHA-256 и размер скачиваемого файла; подмена имени/URL не должна писать вне каталога обновлений.
- Wi-Fi: гость не применяет ход до подтверждения хоста; ход вне очереди/нелегальный/устаревший отклоняется; снимок восстанавливает `GameState` и журнал; обрыв связи не оставляет «висящую» партию.
- Android: adaptive/legacy/round иконки и разрешения не ломают загрузку приложения и существующие ONNX-ассеты; `MulticastLock` освобождается.
- Калибровка: измерения воспроизводимы командами, матчи не ослаблены, подписи уровней не завышены при малой выборке; нейроуровни не откатываются на эвристику.

---

### Task 1: Ядро обновлений (версия, манифест, загрузка, сервис)

**Files:** `src/Nardy.App/Services/Updates/{AppSemanticVersion.cs, UpdateManifest.cs, UpdateAsset.cs, UpdateCheck.cs, UpdateDownloadProgress.cs, UpdateChecker.cs, UpdateDownloader.cs, UpdateService.cs, IUpdateInstaller.cs}`, `tests/Nardy.App.Tests/Updates/{SemanticVersionTests.cs, UpdateManifestTests.cs, UpdateCheckerTests.cs, UpdateDownloaderTests.cs, UpdateServiceTests.cs}`.

**Interfaces:**
- `AppSemanticVersion.Parse(string) -> Result<AppSemanticVersion>`, `CompareTo`, `ToString`.
- `UpdateManifest.Parse(string) -> Result<UpdateManifest>`; `Assets` map platform key -> `UpdateAsset(Name, Url, Sha256, Size)`.
- `UpdateChecker(HttpClient, string manifestUrl, string currentVersion, TimeProvider, ILogger)`; `CheckAsync(CancellationToken) -> Task<Result<UpdateCheck>>` (Newer, Current, Manifest).
- `UpdateDownloader(HttpClient, TimeProvider)`; `DownloadAsync(UpdateAsset, string directory, IProgress<UpdateDownloadProgress>?, CancellationToken) -> Task<Result<string>>` (.part, HTTP status, size, SHA-256, Path.GetFileName).
- `UpdateService(UpdateChecker, UpdateDownloader, IUpdateInstaller, ILogger)`; `CheckAsync`, `DownloadAsync`, `InstallAsync(path)`; `IUpdateInstaller { string PlatformKey { get; } Task<Result> InstallAsync(string filePath, CancellationToken); }`.
- Tests: SemVer prerelease compare (`0.2-preview.10 > 0.2-preview.9 > 0.2-preview`), malformed manifest, missing platform asset, 404/network/timeout errors, current/newer; downloader writes `.part`, rejects bad SHA/size/HTTP, deletes part, progress; service orchestration and no-platform error.

- [x] Шаг 1: написать падающие тесты `SemanticVersionTests`/`UpdateManifestTests`/`UpdateCheckerTests` (stub `HttpMessageHandler`).
- [x] Шаг 2: реализовать `AppSemanticVersion`, `UpdateManifest`, `UpdateAsset`, `UpdateCheck`, `UpdateChecker`; прогнать тесты.
- [x] Шаг 3: написать падающие тесты `UpdateDownloaderTests`/`UpdateServiceTests`; реализовать `UpdateDownloader`, `UpdateService`, `IUpdateInstaller`, `UpdateDownloadProgress`.
- [x] Шаг 4: тесты зелёные; commit.

### Task 2: UI обновлений, платформенные установщики, манифест и workflow

**Files:** `src/Nardy.App/ViewModels/MainViewModel.Updates.cs`, `MainViewModel.cs` (constructor/dependency + partial hook), `src/Nardy.App/AppComposition.cs`, `src/Nardy.App/Views/GameScreen.axaml` (баннер + блок в SettingsSheet), `SettingsSheet.axaml`, `src/Nardy.App/NardyApplication.axaml.cs`, `src/Nardy.App.Desktop/Updates/DesktopUpdateInstaller.cs`, `src/Nardy.App.Desktop/Program.cs`, `src/Nardy.App.Android/Updates/AndroidUpdateInstaller.cs`, `MainActivity.cs`, `AndroidManifest.xml`, `Resources/xml/file_paths.xml`, `tests/Nardy.App.Tests/Support/StubUpdateService.cs`, `ViewModelFixture.cs`, `UpdateViewModelTests.cs`, `LayoutTests.cs`, `ProductionTests.cs`, `tools/make-update-manifest.py`, `.github/workflows/release.yml`.

**Interfaces:**
- `MainViewModel` получает `IUpdateService` (интерфейс с `CheckAsync/DownloadAsync/InstallAsync`; `UpdateService` его реализует); `UpdateViewModel`-свойства/команды в partial: `IsUpdateBannerVisible`, `UpdateTitleText`, `UpdateStatusText`, `IsUpdateAvailable`, `IsUpdateDownloading`, `IsUpdateBusy`, `UpdateProgress`, `UpdateActionText`, `UpdateErrorText`, `CheckUpdatesCommand`, `DownloadUpdateCommand`, `InstallUpdateCommand`, `DismissUpdateCommand`.
- `MainViewModel.CheckUpdatesOnStartAsync()` — один тихий запрос; ошибки только лог; `NardyApplication` вызывает после `OpenHome()`.
- `SettingsSheet` — блок «Обновления» с кнопкой `CheckUpdatesCommand`, статусом, прогрессом, `DownloadUpdateCommand`; баннер `UpdateBanner` в `GameScreen.axaml` (над экранами, под шторками/обучением).
- `tools/make-update-manifest.py --dist <dir> --version <ver> --tag <tag> --out <file>` строит `update.json` по именам `NardyEngine-Setup-*.exe` → `win-x64`, `*-win-x64.zip` (fallback), `*-linux-x64.zip`, `*-osx-x64.zip`, `*-osx-arm64.zip`, `*-android.apk`; SHA-256/размер; release job загружает манифест в релиз `latest` после публикации версии.
- `DesktopUpdateInstaller` PlatformKey по ОС/архитектуре; Windows запускает установщик тихо; Linux/macOS открывают папку; `AndroidUpdateInstaller` кладёт APK в `FilesDir/updates` и открывает через FileProvider; манифест Android: `INTERNET`, `REQUEST_INSTALL_PACKAGES`, provider `ru.nardyengine.app.fileprovider`.

- [x] Шаг 1: тесты `UpdateViewModelTests` (тихий старт, новая/актуальная версия, ошибка, «Позже», скачивание/установка, повторный запуск) и `LayoutTests` (баннер, кнопка в настройках); падение.
- [x] Шаг 2: реализовать `IUpdateService`/`UpdateService` адаптацию, `MainViewModel.Updates.cs`, `AppComposition` регистрацию, `UpdateBanner` и блок настроек; обновить `ViewModelFixture`/smoke; тесты зелёные.
- [x] Шаг 3: реализовать платформенные установщики, `Program`/`MainActivity`, Android-манифест/FileProvider, `tools/make-update-manifest.py` и шаг workflow; тесты `ProductionTests` (разрешения, манифест, workflow); локально прогнать скрипт на тестовом `dist`.
- [x] Шаг 4: тесты зелёные; commit.

### Task 3: Иконки на всех платформах

**Files:** `tools/make-icons.ps1`, `src/Nardy.App/Assets/{nardy.ico, nardy.icns}`, `src/Nardy.App.Desktop/Nardy.App.Desktop.csproj`, `src/Nardy.App.Android/Resources/{mipmap-*/ic_launcher*.png, mipmap-*/ic_launcher_foreground.png, mipmap-anydpi-v26/ic_launcher*.xml, values/colors.xml}`, `src/Nardy.App.Android/AndroidManifest.xml`, `installer/nardy.iss`, `packaging/linux/nardy.desktop`, `.github/workflows/release.yml`, `store/icon-512.png`, `store/icon-192.png`, `tests/Nardy.App.Tests/IconAssetTests.cs`, `ProductionTests.cs`.

- [x] Шаг 1: тесты `IconAssetTests`: наличие и размеры ICO-кадров 16–256, PNG 192/512, всех mipmap + adaptive XML + foreground + colors, ICNS-сигнатура/чанки, `ApplicationIcon` в Desktop.csproj, `Icon` окна, `SetupIconFile`, Android manifest icon/roundIcon, Linux desktop/icon; падение.
- [x] Шаг 2: исправить `make-icons.ps1` (масштаб фона, foreground, ICNS, Linux PNG/desktop) и перегенерировать ассеты; проверить визуально `store/icon-512.png` и маленькие кадры.
- [x] Шаг 3: подключить Windows exe/установщик, Android adaptive, macOS `.app` bundling в release workflow (`nardy.icns` + `Info.plist`), Linux desktop/icon в публикации; обновить `ProductionTests`, `docs/05-development.md`; тесты зелёные.
- [x] Шаг 4: собрать Desktop/Android, проверить иконки в exe/APK; commit.

### Task 4: Чистый выбор сложности

**Files:** `src/Nardy.App/Views/LobbyView.axaml`, `SettingsSheet.axaml`, `MainViewModel.cs` (`OpponentInfoText`), `tests/Nardy.App.Tests/{LayoutTests.cs, MainViewModelTests.cs, EvaluatorCatalogTests.cs, LevelChooserHintTests.cs}`.

- [x] Шаг 1: обновить тесты разметки: в лобби и шторке настроек у уровня нет `LevelMechanismText`, `LevelRecordText`, `ориентир сложности по шкале ЕВСК`, `ModelHint`, `ModelStatusText`; ComboBox `Levels` остаётся; `OpponentInfoText` не содержит «MCTS»/«нейро-MCTS»/«Симуляций»; падение.
- [x] Шаг 2: убрать шумные строки из XAML и `OpponentInfoText`; сохранить модельные свойства для совместимости/тестов; обновить затронутые тесты без ослабления.
- [x] Шаг 3: тесты зелёные; commit.

### Task 5: Сетевой слой LAN

**Files:** `src/Nardy.App/Services/Network/{NetworkOptions.cs, NetworkMessage.cs, NetworkFrameCodec.cs, NetworkBoardCodec.cs, LanNetwork.cs, RoomDiscoveryProtocol.cs, RoomInfo.cs, RoomAnnouncer.cs, RoomWatcher.cs, LanGameHost.cs, LanGameClient.cs, NetworkGameSnapshot.cs, NetworkMove.cs, NetworkSessionEvents.cs}`, `tests/Nardy.App.Tests/Network/{FrameCodecTests.cs, RoomDiscoveryTests.cs, NetworkSnapshotTests.cs, LanLoopbackTests.cs}`.

**Interfaces:**
- `NetworkFrameCodec.WriteAsync/ReadAsync(Stream, NetworkMessage, CancellationToken)` — 4-байтная длина big-endian + UTF-8 JSON, лимит 64 КБ, ошибки `LanProtocolException`/`LanConnectionClosedException`.
- `NetworkMessage` — `Type`, `Protocol`, `RoomCode`, `GuestName`, `Error`, `Variant`, `HostName`, `TcpPort`, `State`, `Moves`, `Move`; типы `join_request`, `join_accepted`, `join_rejected`, `move_request`, `end_turn_request`, `state_update`, `request_rejected`, `ping`, `pong`, `bye`.
- `NetworkGameSnapshot`/`NetworkBoardCodec` — доска, игрок, `TurnStartBoard`, `TurnStartDice`, `TurnMoves`, `AwaitingEndTurn`, `MoveLog`, `MovesPlayed`, `HitsWhite/Black`, `LastMovePoints`, `LastMover`, `DiceStats`; encode/decode `Board`/`Move`/`Dice` без правил.
- `LanGameHost` — `StartHostingAsync(variant, hostName, options, ct)`, `HostInfo`, `JoinRequested` event (`GuestJoinRequest` c Accept/Reject TCS), `MoveRequested`, `EndTurnRequested`, `SendStateAsync`, `RejectRequestAsync`, `StopAsync`; UDP announcer; один гость.
- `LanGameClient` — `JoinAsync(address, port, roomCode, protocol, ct) -> Result<NetworkGameSnapshot>`, `SendMoveRequestAsync(IReadOnlyList<NetworkMove>, ct)`, `SendEndTurnRequestAsync(ct)`, `StateReceived`/`Rejected`/`Disconnected` events, `LeaveAsync`, `Dispose`.
- `RoomWatcher` — `Start(int port=NetworkOptions.DiscoveryPort)`, `RoomsChanged`, `Rooms`; `RoomAnnouncer` — broadcasts endpoints every interval until stopped.
- Tests: frame round-trip/oversize/truncated; discovery magic/version/expiry/loopback; snapshot board/move replay; loopback TCP join→accept→state→move_request→reject/accept→bye, wrong room code/protocol/guest busy.

- [x] Шаг 1: тесты кодека/протокола/снимка; падение; реализовать `NetworkOptions`, `NetworkMessage`, `NetworkFrameCodec`, `NetworkBoardCodec`, `NetworkGameSnapshot`, `NetworkMove`.
- [x] Шаг 2: тесты обнаружения/сети; реализовать `LanNetwork`, `RoomDiscoveryProtocol`, `RoomInfo`, `RoomAnnouncer`, `RoomWatcher`.
- [x] Шаг 3: тесты loopback `LanGameHost`/`LanGameClient`; реализовать хост/клиент с ручным принятием гостя, heartbeat и остановкой.
- [x] Шаг 4: тесты зелёные; commit.

### Task 6: Интеграция Wi-Fi-игры в модель, экран и Android

**Files:** `src/Nardy.App/ViewModels/{MainViewModel.Network.cs, MainViewModel.NetworkLobby.cs, MainViewModel.Home.cs, MainViewModel.Arena.cs, MainViewModel.cs, MainViewModel.Friend.cs, MainViewModel.Turn.cs}`, `src/Nardy.App/Services/Network/*`, `src/Nardy.App/AppComposition.cs`, `src/Nardy.App/Views/{NetworkLobbyView.axaml(.cs), GameScreen.axaml(.cs), LobbyView.axaml}`, `src/Nardy.App/NardyApplication.axaml.cs`, `src/Nardy.App.Desktop/Program.cs`, `src/Nardy.App.Android/MainActivity.cs`, `AndroidManifest.xml`, `tests/Nardy.App.Tests/Network/{NetworkLobbyTests.cs, NetworkGameTests.cs}`, `ViewModelFixture.cs`, `LayoutTests.cs`, `AccessibilityTests.cs`, `HomeNavigationTests.cs`, `FriendGameTests.cs`, `docs` (PROJECT/README/MenuView офлайн-формулировки).

**Interfaces:**
- `AppScreen.NetworkLobby`; `IsNetworkLobbyOpen`, `IsNetworkGame`, `IsNetworkHost`, `IsNetworkGuest`, `NetworkRole`; `OpenNetworkLobbyCommand`, `CreateRoomCommand`, `CancelHostCommand`, `AcceptGuestCommand`, `RejectGuestCommand`, `JoinRoomCommand`, `JoinManualCommand`, `LeaveNetworkCommand`.
- `ILanNetworkService`/`INetworkFactory` (в App): создание watcher/host/client с реальными сокетами, в тестах — loopback/фейк; `MainViewModel` получает зависимость через `AppComposition` и `ViewModelFixture`.
- `MainViewModel.Network.cs`: `StartNetworkHostGame`, `StartNetworkGuest(snapshot)`, `HandleNetworkMoveRequest`, `HandleNetworkEndTurnRequest`, `BroadcastNetworkState`, `ApplyNetworkSnapshot`, `LeaveNetworkAsync`, `IsNetworkRequestPending`, `IsNetworkDisconnected`, `NetworkBannerText`; правила в `GameState`; роли хост=Белые/гость=Чёрные; хост автобросает кубики, рассылает снимки; гость шлёт запросы; отмена/подсказки отключены; результат по цветам; история не пишется.
- UI: кнопка «Играть по Wi-Fi» в `LobbyView` (только `IsFriendSetup`) → `NetworkLobbyView`; список комнат/ручной ввод/хост-код/запрос гостя; в арене экран сети использует общие плашки/доску, оверлей обрыва с «На главную»; Android: `MulticastLock`, `INTERNET`/`ACCESS_NETWORK_STATE`/`ACCESS_WIFI_STATE`/`CHANGE_WIFI_MULTICAST_STATE`.
- Tests: открытие/назад, создание комнаты/ожидание/принятие/отказ, ручное подключение, в loopback два `MainViewModel` (или host+client с fake диспетчером) обмениваются стартом/ходом/подтверждением/отказом/итогом; гость не применяет ход до `state_update`; ход не в свою очередь отклонён; обрыв показывает баннер; `LayoutTests`/`AccessibilityTests`.

- [x] Шаг 1: тесты лобби/навигации/разметки + падение; реализовать `MainViewModel.NetworkLobby.cs`, `NetworkLobbyView.axaml(.cs)`, кнопку входа в `LobbyView`.
- [x] Шаг 2: тесты сетевой партии (loopback) + падение; реализовать `MainViewModel.Network.cs`, ветвления режима, снимки, запросы, автобросок, экран/оверлей, обновить `ViewModelFixture`/smoke.
- [x] Шаг 3: Android разрешения/MulticastLock, Desktop/Android регистрация сети; обновить PROJECT/README/MenuView/listing (офлайн-формулировки); тесты зелёные.
- [x] Шаг 4: commit.

### Task 7: Калибровка нейросетевых уровней Short и Long

**Files:** `src/Nardy.Core/Common/DifficultyLevel.cs`, `src/Nardy.AI/{AiFactory.cs, NeuralMctsMoveSelector.cs}` (при необходимости), `tests/Nardy.Tests/{Common/DifficultyLevelTests.cs, AI/AiFactoryTests.cs, AI/NeuralMctsMoveSelectorTests.cs}`, `tests/Nardy.Bench/*` (если нужны утилиты), `docs/superpowers/reports/calibration-2026-12-19-neural.md`, `docs/superpowers/reports/calibration-raw/calibration-2026-12-19-*.csv`, `models/README.md`, `DECISIONS.md`.

- [x] Шаг 1: зафиксировать исходные замеры: `match --variant short` для пар 10/9, 9/5, 5/1д, 1д/5д (40 партий, seeds серии) и `--variant long` для 10/9, 9/5, 5/1д, 1д/5д (≥10–20 партий, seed серии); сохранить CSV; при необходимости ER/decay Short.
- [x] Шаг 2: по результатам скорректировать алгоритм/параметры нейроуровней (полный перебор своего хода/бюджет/глубина/вариантные профили), тесты TDD; повторить замеры до монотонной или честно ограниченной градации; зафиксировать выборки и Elo/доли.
- [x] Шаг 3: обновить подписи/параметры уровней и тесты под измеренную силу (не завышать при малой выборке); записать отчёт с командами/таблицами/ограничениями и D-033; тесты зелёные.
- [x] Шаг 4: commit.

### Task 8: Финальная проверка, живые прогоны и релиз

- [ ] Шаг 1: `.\check.ps1 -Incremental` (сборка 0 предупреждений/0 ошибок, тесты, `SMOKE: OK`, `--render`), обновить `Nardy.Tests`/`Nardy.App.Tests` при изменении счётчиков.
- [ ] Шаг 2: живой Desktop: главный экран/лобби без шума, иконка exe/окна, баннер обновления/кнопка настроек, Wi-Fi лобби (хост/ручной ввод), при возможности loopback-сессия; Android Release с релизной подписью на планшете: иконка, лобби, Wi-Fi разрешения/лобби.
- [ ] Шаг 3: запуш `main`, CI и Release зелёные, проверить `update.json` в `latest` и новый релиз, обновить план/DECISIONS, итоговый отчёт с ответами и непроверенным.
