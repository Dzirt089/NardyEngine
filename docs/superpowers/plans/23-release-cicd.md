# План этапа 23: публикация на GitHub, CI/CD из `main`, подпись Android, лицензия

Спека: `docs/superpowers/specs/23-release-cicd-spec.md`. Решение: D-030.

## Работы

- [ ] A. Репозиторий: remote `origin`, влит `Initial commit` GitHub (`LICENSE`, `README.md`), описание и темы репозитория.
- [ ] B. Документы: `README.md`, `THIRD-PARTY-NOTICES.md`, D-030, раздел в `docs/05-development.md`, обновление `docs/release-signing.md` (путь резервной копии, проверка отпечатка).
- [ ] C. Release workflow: триггер `push main` + `tags v*` + `workflow_dispatch`, job `version` (авто-версия `0.2-preview.<run>`, тег, android-версии), `publish` с `-p:Version` и upload-artifact, `android` с `NativeLibs` из NuGet и подписью из секретов, единый job `release` через `gh release`, concurrency.
- [ ] D. CI: шаг `NativeLibs` в android-job `ci.yml`, убрать `continue-on-error`; тесты в `check.ps1`/`check.sh` по проектам.
- [ ] E. Ключ: сгенерировать `nardy-release.jks`, резервная копия в `D:\Harness\Work\NardyEngine-keys\` (`.jks`, `.b64`, `credentials.txt`, `README.txt`, ACL), секреты GitHub `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`.
- [ ] F. Пуш `main`, наблюдение CI и Release, проверка ассетов (4 zip + APK), подписи APK (`apksigner`), `aapt dump badging`, версии Desktop.
- [ ] V1. Локально: `dotnet build NardyEngine.sln --no-restore -m:1`; тесты по проектам; `check.ps1` без регрессий.
- [ ] V2. `gh secret list` и отпечаток ключа.
- [ ] V3. Первый автозапуск Release и CI зелёные; повторный пуш после исправлений при необходимости.
- [ ] V4. `git status` чистый, `git log --oneline -3`, `origin/main` совпадает с локальным `main`.
