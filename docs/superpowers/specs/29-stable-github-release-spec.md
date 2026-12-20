# Этап 29: стабильный релиз Nardy Engine в GitHub Releases — спека

**Статус:** выполнено (20.12.2026), стабильный релиз `v0.2.0`: https://github.com/Dzirt089/NardyEngine/releases/tag/v0.2.0.

**Задача.** Довести проект до стабильного релиза в GitHub Releases (тег `v0.2.0`), закрыв обязательные пункты готовности из этапа 28 и переняв лучшие практики подписи и релизной дисциплины из Go-Engine и DnsManager.

## 1. Что взято из соседних проектов

- **Go-Engine** (`D:\Harness\Work-1\Go-Engine`): тег-релиз с обязательным гейтом проверок (`release.yml`: job `verify` → `check.sh` → `build`), проверка подписи APK через `apksigner` и состава APK (модели, `libonnxruntime*.so`, версия через `aapt2`), постоянный Android-ключ из четырёх секретов, `*.p12`/`*.jks` не коммитятся, манифест `update.json` с `sha256`/`size` и неизменяемым тегом, версия из тега, публикация только из зелёного коммита. В Go-Engine нет подписи Desktop/macOS/Linux — это не переносится.
- **DnsManager** (`D:\Projects\DnsManager`): Windows-файлы подписываются удалённо через **SignPath Foundation** (`Submit-SigningRequest`, токен `SIGNPATH_API_TOKEN`, `OrganizationId/ProjectSlug/SigningPolicySlug`), тестовый гейт `dotnet build/test` до подписи и `vpk pack`; версия из тега; `releases/latest/download` как стабильный канал. Для NardyEngine SignPath пока не подключён (нет `SIGNPATH_API_TOKEN` и проекта в SignPath), поэтому текущий Authenticode-сертификат сохраняется, а предупреждение SmartScreen фиксируется в known issues; переход на SignPath описан в `docs/release-signing.md` как рекомендуемый путь без изменения структуры релиза.

## 2. Изменения

1. **Версия stable по умолчанию.** `Directory.Build.props`: `VersionPrefix=0.2.0` без `VersionSuffix`; `AppVersion.Display` → «Версия 0.2.0»; Android defaults: `ApplicationDisplayVersion=0.2.0`, `ApplicationVersion=2` (в CI переопределяется `versionCode = GITHUB_RUN_NUMBER`). Обновить тесты версии.
2. **Version job release.yml.**
   - Тег `v*` обязан иметь формат `vX.Y.Z` (стабильный) и указывать на текущий `main` HEAD (иначе ошибка).
   - Ручной `workflow_dispatch` позволяет стабильную/заданную версию; push в `main` по-прежнему даёт `0.2-preview.<run_number>` (prerelease).
   - `prerelease` — только при наличии `-` в версии; стабильный релиз создаётся с `--latest`, превью — с `--prerelease`.
   - `versionCode` Android = `GITHUB_RUN_NUMBER` (монотонный для всех сборок).
3. **Тестовый гейт.** Новый job `verify` в `release.yml` на `ubuntu-latest`: `bash ./check.sh --restore` с `NARDY_STRENGTH=1` (запускает и долгие тесты силы wildbg). `publish`, `android` и `release` зависят от `verify`. Для stable-релиза не допускается красный коммит. Два теста контракта `models/short.onnx` остаются пропущенными (модель не поставляется; короткие нарды используют wildbg) — это фиксируется в known issues и release checklist.
4. **Android-подпись как в Go-Engine.** В `release.yml` отсутствие секретов Android — ошибка (никакого debug-ключа в релизе); после сборки:
   - `apksigner verify --print-certs` и `apksigner verify`;
   - SHA-256 сертификата равен закреплённому `015fe30682a0e146548921c1128eed519295308c4eabab9fca8dababe7d2b0aa`;
   - `aapt2 dump badging` подтверждает `versionName`/`versionCode`;
   - внутри APK есть все четыре `assets/Models/*.onnx` и `lib/arm64-v8a/libonnxruntime.so`, `lib/armeabi-v7a/libonnxruntime.so`.
   - `.gitignore`: запрет на `*.pfx`, `*.p12`, `*.jks`, `*.keystore`, `*.snk`.
5. **Windows/Desktop.** Проверка подписи exe и установщика усиливается: требуется `SignerCertificate` (субъект содержит `CN=Nardy Engine`) и штамп времени; для самоподписанного сертификата `Status=UnknownError` ожидаем и документируется. Документация: переход на SignPath Foundation (как в DnsManager) и на сертификат УЦ без изменения схемы секретов.
6. **Канал обновлений.** Манифест `update.json` генерируется в том же job `release` до GPG-подписи, подписывается `.asc` и прикладывается к версионированному релизу. Релиз `latest` обновляется **только стабильными** релизами (`! prerelease`); превью больше не перезаписывает стабильный канал. `latest` получает `update.json`, `update.json.asc` и публичный ключ. Добавлен тест, что стабильная версия `0.2.0` новее `0.2-preview.99`.
7. **Матрица обновлений.** `DesktopUpdateInstaller.PlatformKey` возвращает только реально публикуемые ключи (`win-x64`, `linux-x64`, `osx-arm64`, `osx-x64`); несуществующие `win-arm64`/`linux-arm64` удаляются. Добавлен статический тест.
8. **Документация.** `docs/08-known-issues.md` (предупреждения Windows/macOS, ручная установка Linux/macOS, ARM-only Android, брандмауэр, ограничения калибровки, отмена хода, отсутствие онлайна/рейтингов/куба, 2 пропуска short.onnx, непроверенный osx-x64 smoke); `docs/release-checklist.md`; актуализация `README.md`, `store/listing.md`, `docs/05-development.md`, `docs/release-signing.md`; `DECISIONS.md` D-036. Формулировка о калибровке уровней смягчается: длинные нейроуровни подтверждены частично.
9. **Проверки.** `check.ps1 -Incremental` (с `NARDY_STRENGTH=1` — 550/552, 2 skip; без — 546/552, 6 skip), `ProductionTests`/`SemanticVersionTests`, локальная сборка подписанного Android Release с проверкой `apksigner`/`aapt2`, живой прогон stable-версии на двух Android и Desktop, проверка всех подписей скачанных ассетов.
10. **Выпуск.** Коммит и push в `main` (preview `0.2-preview.17` не трогает `latest`), аннотированный тег `v0.2.0` на этом же коммите, Release `v0.2.0` (stable, latest) с подписанными ассетами; проверка установки на двух устройствах и Desktop.
