# Этап 35: исправление ложного обновления и переход на стабильные релизы — план

**Spec:** `docs/superpowers/specs/35-stable-releases-update-fix-spec.md`

- [x] Шаг 1: `.github/workflows/release.yml` — push в `main` выпускает следующий стабильный патч от последнего тега `vX.Y.Z` (`git ls-remote` + `sort -V`), тег создаёт job `release` с `--latest`; убрать превью-ветку, `prerelease`-условия и триггер push тега; `workflow_dispatch` принимает только `X.Y.Z`; `latest/update.json` обновляется каждым релизом.
- [x] Шаг 2: версия по умолчанию `0.2.1` — `Directory.Build.props`, `src/Nardy.App.Android/Nardy.App.Android.csproj`; тесты `ProductionTests` обновлены и дополнены проверкой стабильного автовыпуска; примеры в `tools/make-update-manifest.py`.
- [x] Шаг 3: документация — `docs/release-checklist.md`, `docs/05-development.md`, `README.md`, `docs/08-known-issues.md`, `docs/release-signing.md`, `DECISIONS.md` (D-041), спека/план 34.
- [x] Шаг 4: `NARDY_STRENGTH=1 check.ps1 -Incremental`, коммит `ca971c8` и push в `main`.
- [x] Шаг 5: CI #28 успешен; Release #30 успешен (все джобы, включая macOS и `release`), опубликован стабильный `v0.2.1` (не prerelease, Latest); ассеты скачаны, `update.json` и `latest/update.json` указывают на `0.2.1`/`v0.2.1`, SHA-256 APK совпал с `SHA256SUMS.txt`, `aapt2`: `versionName 0.2.1` / `versionCode 30`.
- [x] Шаг 6: на телефоне `WKUYD22914002755` (был `0.2-preview.29`, `versionCode 29`) проверены баннер «Доступно обновление 0.2.1.», скачивание, установка через системный установщик (`versionCode 30`, `versionName 0.2.1`), отсутствие баннера и «Установлена самая свежая версия (0.2.1).» в «О программе», `logcat -b crash` пуст; полноэкранный режим и партия проверены на том же коде приложения в `0.2-preview.29` (этап 34); документация обновлена, коммит `[skip ci]`.
