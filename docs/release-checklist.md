# Чек-лист стабильного релиза Nardy Engine

Каждый push в `main` выпускает следующий стабильный релиз `vX.Y.(Z+1)`: job `version` находит последний стабильный тег `vX.Y.Z` в `origin` и увеличивает patch (например, `v0.2.0` → `v0.2.1`), а тег `vX.Y.(Z+1)` создаёт job `release`. Превью-релизов нет. Ручной запуск `workflow_dispatch` с версией `X.Y.Z` выпускает заданную стабильную версию.

## До пуша в `main`

- [ ] `git status` чистый, все изменения в `main`, CI на последнем коммите зелёный.
- [ ] Версия по умолчанию в `Directory.Build.props` (`VersionPrefix`) и в `src/Nardy.App.Android/Nardy.App.Android.csproj` (`ApplicationDisplayVersion`) совпадает с ожидаемой версией следующего релиза (`0.2.1` для `v0.2.1`); тесты версии обновлены.
- [ ] Секреты репозитория на месте: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`, `WINDOWS_CERT_PFX_BASE64`, `WINDOWS_CERT_PASSWORD`, `GPG_PRIVATE_KEY`, `GPG_PASSPHRASE`.
- [ ] Локальная полная проверка с тестами силы: Windows `$env:NARDY_STRENGTH='1'; .\check.ps1 -Restore` или Linux/macOS `NARDY_STRENGTH=1 ./check.sh --restore`. Ожидается 0 ошибок, 2 пропуска `short.onnx` из 552 в `Nardy.Tests`, 0 пропусков в `Nardy.App.Tests`, `SMOKE: OK`, PNG `--render` 1100×660.
- [ ] Проверены `docs/08-known-issues.md` и release notes; нет незакрытых критичных проблем.
- [ ] Отдельный тег создавать не нужно: job `release` создаёт тег `vX.Y.Z` на коммите `main`.

## Запуск и контроль workflow

- [ ] `git push origin main` (или ручной `workflow_dispatch` с версией `X.Y.Z`, если нужен явный номер).
- [ ] Job `verify` (Linux, `NARDY_STRENGTH=1`, `check.sh --restore`) успешен до `publish`, `android`, `release`.
- [ ] `publish` собрал и подписал `win-x64`, `linux-x64`, `osx-arm64`, `osx-x64`; установщик Windows содержит приложение и 4 модели; macOS прошёл `codesign --verify --deep --strict`; `--smoke` успешен для Linux, Windows и `osx-x64` (родной Intel-раннер); для `osx-arm64` (кросс-сборка) `--smoke` не запускается.
- [ ] `android` собрал Release только с постоянным ключом; `apksigner` подтвердил отпечаток `015fe30682a0e146548921c1128eed519295308c4eabab9fca8dababe7d2b0aa`; `aapt2` подтвердил `versionName X.Y.Z`/`versionCode`; в APK все 4 модели и `libonnxruntime.so` для двух ABI.
- [ ] `release` создал обычный (не prerelease) GitHub Release с `--latest`, приложил zip, установщик, APK, `update.json`, `update.json.asc`, `nardy-release-key.asc`, `SHA256SUMS.txt` и `.asc`; `latest/update.json` указывает на этот тег.

## После публикации

- [ ] Скачать ассеты из тега: `sha256sum -c SHA256SUMS.txt`; `gpg --verify` для `SHA256SUMS.txt.asc`, `update.json.asc` и всех `NardyEngine-*.asc`.
- [ ] `Get-AuthenticodeSignature` установщика и exe: субъект `CN=Nardy Engine` и штамп времени (статус `UnknownError` ожидаем для самоподписанного; для CA-сертификата — `Valid`).
- [ ] `apksigner verify --print-certs` APK: отпечаток совпадает; `aapt2 dump badging`: `versionName` равен версии релиза, `versionCode` равен номеру релизного запуска.
- [ ] Установить установщик Windows на чистый профиль/машину и APK на Android-устройство; проверить запуск, версию, модели, одну партию с ИИ. На устройстве с прошлой версией проверить предложение обновления: баннер «Доступно обновление X.Y.Z.», скачивание и установку через приложение, затем отсутствие баннера и «Установлена самая свежая версия (X.Y.Z).» в «О программе».
- [ ] Проверить `https://github.com/Dzirt089/NardyEngine/releases/download/latest/update.json`: версия совпадает с релизом, ссылки ведут на его тег.
- [ ] Обновить `docs/08-known-issues.md` и `DECISIONS.md`, если выявились новые ограничения; коммит документации можно запушить с `[skip ci]`, чтобы не выпускать лишний релиз.

## Если релиз сломан

Не перезаписывать опубликованный тег без крайней необходимости. Исправить ошибку в `main` и запушить: следующий релиз автоматически получит патч `vX.Y.(Z+1)` и не затронет уже опубликованный тег; старый релиз пометить как broken в release notes либо выпустить явную версию через `workflow_dispatch`.
