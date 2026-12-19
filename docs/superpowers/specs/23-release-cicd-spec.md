# Спека 23: публикация на GitHub, CI/CD по выпуску версий из `main`, подпись Android и лицензия

Дата: 19.12.2026. Основание: поручение владельца: репозиторий <https://github.com/Dzirt089/NardyEngine> (public), ключи генерировать, разрешение на настройку, «Нужна лицензия MIT и прочее». Решение: D-030.

## 1. Цель

Опубликовать код в GitHub, настроить автоматический выпуск версий при каждом пуше/слиянии в `main` (Desktop-архивы для Windows/Linux/macOS и подписанный Android APK в одном GitHub Release), инициализировать постоянный ключ подписи Android с резервной копией рядом с папкой проекта вне репозитория, оформить MIT-лицензию, README и уведомления о третьих сторонах. Правила игры, Core/AI/Problems/AI.Onnx, тексты D-019 и пакеты не меняются.

## 2. Репозиторий

1. Remote `origin` → `https://github.com/Dzirt089/NardyEngine.git`, ветка `main`; `Initial commit` GitHub (LICENSE MIT «Copyright (c) 2026 Илья», README.md) вливается в локальную историю `--allow-unrelated-histories`, история не переписывается.
2. В git не попадают: `src/Nardy.App.Android/Xamarin/`, `NativeLibs/`, `artifacts/`, `.dotnet-home/`, ключи подписи и пароли. Репозиторий public.
3. Описание и темы репозитория задаются через `gh repo edit` (настольные и мобильные нарды, C#, Avalonia, .NET 8).

## 3. CI/CD: выпуск из `main`

1. `.github/workflows/release.yml` запускается на `push` в `main`, `push` тегов `v*` и `workflow_dispatch` (вход `version`, необязательный).
2. Job `version` вычисляет:
   - для push в `main` и пустого `workflow_dispatch`: версия `0.2-preview.<run_number>`, тег `v0.2-preview.<run_number>`, prerelease;
   - для тега `vX`: версия `X`, тег как есть; для ручного входа — `version`/`v<version>`; признак prerelease — есть `-`;
   - для Android: `android_version_name` (`0.2-preview.N` → `0.2.N`, чистая версия — как есть) и `android_version_code` = `github.run_number` (растёт от запуска к запуску).
3. Job `publish` (матрица win-x64/linux-x64/osx-arm64/osx-x64): `dotnet publish` с `-p:Version=<версия>` (AppVersion показывает её), `--smoke`, архивы и `actions/upload-artifact`.
4. Job `android` (ubuntu): Java 17, .NET 8, workload android, `NativeLibs` из полного `Microsoft.ML.OnnxRuntime` (версия берётся из `src/Directory.Packages.props`): скачать nupkg с nuget.org, распаковать `runtimes/android/native/onnxruntime.aar` → `jni/arm64-v8a|armeabi-v7a/libonnxruntime.so` → `src/Nardy.App.Android/NativeLibs/`; подпись — постоянным ключом из секретов (`ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`), без секретов — отладочным ключом с предупреждением; сборка с `-p:Version`, `-p:ApplicationDisplayVersion`, `-p:ApplicationVersion`; APK в `dist/NardyEngine-<тег>-android.apk` и `actions/upload-artifact`.
5. Job `release` (ubuntu, `contents: write`): скачивает оба артефакта в `dist/`, создаёт GitHub Release с тегом (`gh release create … --target <sha> --generate-notes [--prerelease]`) или догружает файлы в существующий (`gh release upload --clobber`). Concurrency-группа `release-<ref>` без отмены, чтобы релизы шли последовательно.
6. `.github/workflows/ci.yml`: Android-job получает тот же шаг `NativeLibs` и перестаёт быть `continue-on-error`; тесты в `check.ps1`/`check.sh` идут по проектам (`Nardy.Tests`, `Nardy.App.Tests`) — обход известной гонки таймаута 60 с при запуске `dotnet test` на решении.

## 4. Ключ подписи Android

1. Генерируется постоянный ключ PKCS12: `nardy-release.jks`, alias `nardy-release`, RSA 2048, срок 10 000 дней, DName `CN=Nardy Engine, O=Nardy Engine, C=RU`; пароль — случайные 24+ символа.
2. Резервная копия — **рядом с папкой проекта вне репозитория**: `D:\Harness\Work\NardyEngine-keys\` (`nardy-release.jks`, `nardy-release.jks.b64`, `credentials.txt`, `README.txt`); ACL папки — только текущий пользователь, SYSTEM и администраторы. В репозиторий ключи не копируются.
3. Секреты GitHub (`gh secret set`): `ANDROID_KEYSTORE_BASE64` (содержимое `.b64`), `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`.
4. `docs/release-signing.md` дополняется фактическим путём резервной копии и проверкой отпечатка; локальная Release-сборка с постоянным ключом подписывается параметрами `-p:AndroidKeyStore=true -p:AndroidSigningKeyStore=… -p:AndroidSigningKeyAlias=… -p:AndroidSigningKeyPass=… -p:AndroidSigningStorePass=…`.
5. Переход с отладочного ключа на постоянный: старые сборки на телефонах удаляются перед установкой нового APK (подпись другая).

## 5. Лицензия, README, уведомления

1. `LICENSE` — MIT, «Copyright (c) 2026 Илья» (из `Initial commit` GitHub), не меняется.
2. `README.md` — описание, возможности, скриншоты/иконка из `store/`, требования, сборка и запуск Desktop/Android, проверки, структура решения, релизы из `main`, подпись и ключи, лицензия.
3. `THIRD-PARTY-NOTICES.md` — библиотеки и лицензии: Avalonia (MIT), SkiaSharp (MIT), Microsoft.Extensions.* (MIT), Microsoft.ML.OnnxRuntime (MIT), xUnit/Test SDK (тесты, не распространяются), модели wildbg (CC0 1.0, `models/README.md`).
4. `DECISIONS.md` — D-030; `docs/05-development.md` — раздел о релизах и ключах.

## 6. Проверка

1. `dotnet build NardyEngine.sln --no-restore -m:1`; `Nardy.App.Tests` и `Nardy.Tests` по отдельности — зелёные; `check.ps1`/`check.sh` не ломаются.
2. `gh secret list` — 4 секрета; отпечаток ключа совпадает с `credentials.txt`.
3. Пуш `main` → запускаются CI и Release; все job зелёные; в GitHub Release лежат 4 zip и APK.
4. Скачанный APK: `apksigner verify --print-certs` — SHA-256 постоянного ключа; `aapt dump badging` — `versionName 0.2.<N>`, `versionCode <N>`, label «Нарды», иконка; `version` в Desktop-архиве — `0.2-preview.<N>`.
5. `git status` чистый; `origin/main` = локальный `main`.
