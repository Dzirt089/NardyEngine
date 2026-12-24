# Чек-лист стабильного релиза Nardy Engine

Стабильный релиз — тег `vX.Y.Z` на текущем `HEAD` ветки `main`. Push в `main` без тега выпускает только preview `0.2-preview.<номер запуска>`; он не обновляет стабильный манифест `latest`.

## До тега

- [ ] `git status` чистый, все изменения в `main`, CI на последнем коммите зелёный.
- [ ] Версия по умолчанию в `Directory.Build.props` совпадает с версией релиза (`0.2.0` для `v0.2.0`); тесты версии обновлены.
- [ ] Секреты репозитория на месте: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`, `WINDOWS_CERT_PFX_BASE64`, `WINDOWS_CERT_PASSWORD`, `GPG_PRIVATE_KEY`, `GPG_PASSPHRASE`.
- [ ] Локальная полная проверка с тестами силы: Windows `$env:NARDY_STRENGTH='1'; .\check.ps1 -Restore` или Linux/macOS `NARDY_STRENGTH=1 ./check.sh --restore`. Ожидается 0 ошибок, 2 пропуска `short.onnx` из 552 в `Nardy.Tests`, 0 пропусков в `Nardy.App.Tests`, `SMOKE: OK`, PNG `--render` 1100×660.
- [ ] Проверены `docs/08-known-issues.md` и release notes; нет незакрытых критичных проблем.
- [ ] Аннотированный тег `vX.Y.Z` создан на том же коммите, что и `HEAD` `main`.

## Запуск и контроль workflow

- [ ] `git push origin main` (при необходимости вместе с тегом `vX.Y.Z`); для stable-релиза тег указывает ровно на `HEAD` `main`, иначе job `version` остановит выпуск.
- [ ] Job `verify` (Linux, `NARDY_STRENGTH=1`, `check.sh --restore`) успешен до `publish`, `android`, `release`.
- [ ] `publish` собрал и подписал `win-x64`, `linux-x64`, `osx-arm64`, `osx-x64`; установщик Windows содержит приложение и 4 модели; macOS прошёл `codesign --verify --deep --strict`; `--smoke` успешен для Linux, Windows и `osx-x64` (родной Intel-раннер); для `osx-arm64` (кросс-сборка) `--smoke` не запускается.
- [ ] `android` собрал Release только с постоянным ключом; `apksigner` подтвердил отпечаток `015fe30682a0e146548921c1128eed519295308c4eabab9fca8dababe7d2b0aa`; `aapt2` подтвердил `versionName`/`versionCode`; в APK все 4 модели и `libonnxruntime.so` для двух ABI.
- [ ] `release` создал обычный (не prerelease) GitHub Release с `--latest`, приложил zip, установщик, APK, `update.json`, `update.json.asc`, `nardy-release-key.asc`, `SHA256SUMS.txt` и `.asc`; `latest/update.json` указывает на этот тег.

## После публикации

- [ ] Скачать ассеты из тега: `sha256sum -c SHA256SUMS.txt`; `gpg --verify` для `SHA256SUMS.txt.asc`, `update.json.asc` и всех `NardyEngine-*.asc`.
- [ ] `Get-AuthenticodeSignature` установщика и exe: субъект `CN=Nardy Engine` и штамп времени (статус `UnknownError` ожидаем для самоподписанного; для CA-сертификата — `Valid`).
- [ ] `apksigner verify --print-certs` APK: отпечаток совпадает; `aapt2 dump badging`: `versionName 0.2.0`, `versionCode` равен номеру релизного запуска.
- [ ] Установить установщик Windows на чистый профиль/машину и APK на два Android-устройства; проверить запуск, версию «0.2.0», модели, одну партию с ИИ и Wi-Fi-партию Android↔Android и Desktop↔Android.
- [ ] Проверить `https://github.com/Dzirt089/NardyEngine/releases/download/latest/update.json`: версия `0.2.0`, ссылки ведут на тег `v0.2.0`.
- [ ] Обновить `docs/08-known-issues.md` и `DECISIONS.md`, если выявились новые ограничения; коммит документации можно запушить с `[skip ci]`, чтобы не выпускать лишний preview.

## Если релиз сломан

Не перезаписывать опубликованный stable-тег без крайней необходимости. Исправить ошибку в `main`, выпустить новый тег `vX.Y.(Z+1)`; старый релиз пометить как broken в release notes. Preview-сборки продолжают выходить из `main` и не затрагивают `latest`.
