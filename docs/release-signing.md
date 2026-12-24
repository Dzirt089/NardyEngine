# Подпись сборок Nardy Engine (этап 22, §4; этап 23)

Ключи и пароли **не хранятся в git**: отладочный ключ `src/Nardy.App.Android/Xamarin/` указан в `.gitignore`,
постоянный релизный ключ живёт в секретах GitHub Actions. Случайно закоммиченный ключ считается скомпрометированным
и заменяется по чек-листу ротации ниже.

## Резервная копия ключей рядом с папкой проекта (этап 23)

Постоянный релизный ключ создан 19.12.2026 (PKCS12, alias `nardy-release`, RSA 2048, 10 000 дней).
Кроме секретов GitHub, его резервная копия лежит **рядом с папкой проекта, вне репозитория**:

```
D:\Harness\Work\NardyEngine-keys\
  nardy-release.jks          — сам ключ (PKCS12)
  nardy-release.jks.b64      — тот же файл в base64 для секрета ANDROID_KEYSTORE_BASE64
  credentials.txt            — alias, пароли, отпечаток SHA-256, дата создания
  README.txt                 — что это и как восстановить
```

- Папка имеет ACL только для текущего пользователя, `SYSTEM` и администраторов (`icacls`).
- Копировать файлы в `D:\Harness\Work\NardyEngine\` нельзя: репозиторий публичный.
- `nardy-release.jks.b64` загружается в секрет `ANDROID_KEYSTORE_BASE64` (`gh secret set`).
- Отпечаток SHA-256 из `credentials.txt` должен совпадать с `Signer #1 certificate SHA-256 digest` из
  `apksigner verify --print-certs` у APK из GitHub Release.

Автовыпуск: каждый push в `main` запускает `.github/workflows/release.yml`, который выпускает следующий стабильный релиз `vX.Y.(Z+1)`, подписывает Android APK
постоянным ключом из секретов, перечисленных в §3, и прикладывает его к GitHub Release вместе с Desktop-архивами.

Локальная сборка с постоянным ключом из резервной копии (подставить пароли из `credentials.txt`):

```powershell
dotnet build src\Nardy.App.Android -c Release -m:1 `
  -p:AndroidKeyStore=true `
  -p:AndroidSigningKeyStore=D:\Harness\Work\NardyEngine-keys\nardy-release.jks `
  -p:AndroidSigningKeyAlias=nardy-release `
  -p:AndroidSigningKeyPass=<пароль> `
  -p:AndroidSigningStorePass=<пароль>
```

## 1. Desktop

Все Desktop-артефакты подписываются в `.github/workflows/release.yml` (джоб `publish` и финальный джоб `release`). В Go-Engine (`D:\Harness\Work-1\Go-Engine`) Desktop-подписи нет вовсе, поэтому схема NardyEngine остаётся полнее; в DnsManager (`D:\Projects\DnsManager`) Windows-приложение подписывается удалённо через SignPath Foundation — это рекомендуемый путь для NardyEngine, когда будет заведён проект в SignPath и добавлены секреты (`SIGNPATH_API_TOKEN`, ID организации/проекта/политики), чтобы убрать предупреждение SmartScreen.

- **Windows.** `Nardy.App.Desktop.exe` в публикации и установщик `NardyEngine-Setup-<тег>.exe` подписываются Authenticode
  (`signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256`) самоподписанным сертификатом кода
  `CN=Nardy Engine, O=Nardy Engine, C=RU` (RSA 3072, SHA-256, срок 10 лет). PFX лежит вне git:
  `D:\Harness\Work\NardyEngine-keys\windows\nardy-codesign.pfx`, base64 и пароль загружены в секреты
  `WINDOWS_CERT_PFX_BASE64` и `WINDOWS_CERT_PASSWORD`; публичный сертификат — `packaging/windows/nardy-codesign.cer`
  (SHA-1 отпечаток `F67DDBF60A8811FCB08C0B3B9FA5D80952C8B007`). Проверка: `Get-AuthenticodeSignature <файл>` должен
  показать `SignerCertificate` с этим субъектом и штамп времени; `Status` будет `UnknownError`, пока сертификат
  не добавлен в доверенные (это ожидаемо для самоподписанного сертификата, SmartScreen тоже предупредит).
  Workflow проверяет наличие `SignerCertificate`, штамп времени (`TimeStamperCertificate`) и допустимый статус
  (`Valid` для УЦ или `UnknownError` для самоподписанного). Для замены на сертификат удостоверяющего центра достаточно
  обновить те же два секрета — workflow менять не нужно. Для бесплатной OSS-подписи через SignPath Foundation
  (как в DnsManager) нужен отдельный проект SignPath и токен; схема подключения — `Submit-SigningRequest` из
  `D:\Projects\DnsManager\.github\workflows\release.yml`.
- **macOS.** В шаге «Архив» собирается `Nardy Engine.app`, затем выполняется ad-hoc подпись
  `codesign --force --deep --sign - "Nardy Engine.app"` и проверка `codesign --verify --deep --strict --verbose=2`.
  Сертификата Apple Developer ID и нотаризации нет: Gatekeeper предупредит при первом запуске, но подпись бандла
  целостна и проверяема. При появлении Developer ID подпись заменяется на него без изменения структуры релиза.
  Ограничение зафиксировано в `docs/08-known-issues.md`.
- **Linux.** В финальном джобе `release` для всех `NardyEngine-*`, а также `update.json` создаются detached-подписи
  GPG `.asc`, `SHA256SUMS.txt` и `SHA256SUMS.txt.asc`. Ключ подписи — Ed25519
  `D3AA130DB087B1C467BAFC60023341CF29F8BC1D` («Nardy Engine Release Signing <release@nardyengine.local>»),
  публичная часть — `packaging/nardy-release-key.asc`, приватная и пароль — в секретах `GPG_PRIVATE_KEY` и
  `GPG_PASSPHRASE` (резервная копия в `D:\Harness\Work\NardyEngine-keys\gpg\`). Проверка:
  `gpg --import packaging/nardy-release-key.asc`, затем `gpg --verify SHA256SUMS.txt.asc SHA256SUMS.txt`
  и `gpg --verify <файл>.asc <файл>`; хэши — `sha256sum -c SHA256SUMS.txt`.

**Брандмауэр Windows и Wi-Fi-игра.** Установщик ставится в профиль пользователя без UAC, поэтому правило
брандмауэра не добавляет. На обычной Windows при первом создании комнаты система показывает запрос
«Разрешить доступ» — нужно отметить частную сеть. Если запросы отключены, добавьте правило от имени администратора:
`New-NetFirewallRule -DisplayName "Nardy Engine (Wi-Fi)" -Direction Inbound -Program "$env:LOCALAPPDATA\Programs\Nardy Engine\Nardy.App.Desktop.exe" -Action Allow -Profile Private`. Без этого Android-гость увидит комнату по UDP, но TCP-подключение завершится таймаутом.

## 2. Android: два уровня ключей

| Где | Ключ | Как задаётся |
|---|---|---|
| Локальная Release-сборка | проектный отладочный `src/Nardy.App.Android/Xamarin/Mono for Android/debug.keystore` (alias `androiddebugkey`, пароли `android`) | `Nardy.App.Android.csproj`: условие `Configuration == Release and Exists(...)` выставляет `AndroidKeyStore=true`, `AndroidSigningKeyStore`, `AndroidSigningKeyAlias`, `AndroidSigningKeyPass`, `AndroidSigningStorePass` |
| CI-релиз с секретами | постоянный релизный ключ из секретов репозитория | `.github/workflows/release.yml`, джоб `android`: ключ восстанавливается из `ANDROID_KEYSTORE_BASE64` в `$RUNNER_TEMP/release.keystore`, параметры `-p:AndroidKeyStore=true -p:AndroidSigningKeyStore=...` перекрывают проектные |
| CI-релиз без секретов | — | джоб `android` падает с ошибкой: релизный APK без постоянного ключа не собирается (этап 29, по образцу Go-Engine) |

После сборки джоб `android` проверяет `apksigner verify --print-certs`, закреплённый SHA-256 сертификата
`015fe30682a0e146548921c1128eed519295308c4eabab9fca8dababe7d2b0aa`, `aapt2 dump badging` (`versionName`/`versionCode`)
и наличие четырёх моделей и `libonnxruntime.so` для `arm64-v8a` и `armeabi-v7a` внутри APK. Закрытые форматы
`*.pfx`, `*.p12`, `*.jks`, `*.keystore`, `*.snk` перечислены в `.gitignore`.

Параметры командной строки MSBuild главнее свойств проекта: `dotnet build src/Nardy.App.Android -c Release -m:1`
с `-p:AndroidKeyStore=true -p:AndroidSigningKeyStore=<путь> -p:AndroidSigningKeyAlias=<alias> -p:AndroidSigningKeyPass=<пароль> -p:AndroidSigningStorePass=<пароль>` подписывает постоянным ключом.

## 3. Секреты репозитория для CI

| Секрет | Что содержит |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | base64-файла `.jks`/`.keystore` постоянного релизного ключа |
| `ANDROID_KEYSTORE_PASSWORD` | пароль хранилища ключей |
| `ANDROID_KEY_ALIAS` | имя ключа в хранилище |
| `ANDROID_KEY_PASSWORD` | пароль ключа |

Перегнать ключ в base64 (PowerShell):

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\keys\nardy-release.jks")) | Set-Clipboard
```

или одной строкой без буфера:

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\keys\nardy-release.jks")) > android-keystore.b64
```

Base64 вставляется в `ANDROID_KEYSTORE_BASE64` (GitHub → Settings → Secrets and variables → Actions → New repository secret).
Файл `android-keystore.b64` после загрузки удаляется с диска, в git не добавляется.

## 4. Создать постоянный релизный ключ (один раз)

```powershell
keytool -genkeypair -v `
  -keystore C:\keys\nardy-release.jks -alias nardy-release `
  -keyalg RSA -keysize 2048 -validity 10000 `
  -dname "CN=Nardy Engine, O=Nardy Engine, C=RU"
```

`keytool` входит в JDK 17; если его нет в `PATH`, путь можно взять из `$env:JAVA_HOME\bin\keytool.exe`
(локально, например, `C:\Program Files\Microsoft\jdk-17.0.16.8-hotspot\bin\keytool.exe`).

Пароли keytool спросит интерактивно; они же вносятся в секреты `ANDROID_KEYSTORE_PASSWORD` и `ANDROID_KEY_PASSWORD`.
Хранилище `C:\keys\nardy-release.jks` хранится вне репозитория (например, в менеджере паролей или защищённом хранилище).
Потеря постоянного ключа означает, что новые APK нельзя установить обновлением поверх старых (Android отклонит
установку из-за другой подписи), — тогда пользователям придётся удалить приложение, а ключ — выпустить заново.

## 5. Проверка подписи

```powershell
& "C:\Program Files (x86)\Android\android-sdk\build-tools\36.0.0\apksigner.bat" verify --print-certs `
  src\Nardy.App.Android\bin\Release\net8.0-android34.0\ru.nardyengine.app-Signed.apk
```

Отпечаток SHA-256 в выводе должен совпадать с отпечатком постоянного ключа (`keytool -list -v -keystore ...`).

## 6. Чек-лист ротации

1. Создать новый ключ (`keytool -genkeypair`, §4), сохранить `.jks` и пароли вне репозитория.
2. Загрузить base64 в `ANDROID_KEYSTORE_BASE64`, обновить `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`.
3. Собрать пробный APK джобом `android` по тегу `v*`, проверить `apksigner verify --print-certs` — отпечаток новый.
4. Проверить установку на чистом устройстве (`adb install`) и обновление поверх предыдущей сборки тем же ключом.
5. Удалить старые секреты, а `.jks` старого ключа — из хранилища; записать дату ротации в этот файл.
6. Если старый ключ был скомпрометирован (попал в git/переписку) — поменять Application ID в Play Console/магазине
   нельзя, поэтому ключ меняется только вместе с новой публикацией и предупреждением пользователей в описании релиза.
