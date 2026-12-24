# Этап 35: исправление ложного обновления и переход на стабильные релизы — план

**Spec:** `docs/superpowers/specs/35-stable-releases-update-fix-spec.md`

- [ ] Шаг 1: `.github/workflows/release.yml` — push в `main` выпускает следующий стабильный патч от последнего тега `vX.Y.Z` (`git ls-remote` + `sort -V`), тег создаёт job `release` с `--latest`; убрать превью-ветку, `prerelease`-условия и триггер push тега; `workflow_dispatch` принимает только `X.Y.Z`; `latest/update.json` обновляется каждым релизом.
- [ ] Шаг 2: версия по умолчанию `0.2.1` — `Directory.Build.props`, `src/Nardy.App.Android/Nardy.App.Android.csproj`; тесты `ProductionTests` обновлены и дополнены проверкой стабильного автовыпуска; примеры в `tools/make-update-manifest.py`.
- [ ] Шаг 3: документация — `docs/release-checklist.md`, `docs/05-development.md`, `README.md`, `docs/08-known-issues.md`, `docs/release-signing.md`, `DECISIONS.md` (D-041), спека/план 34.
- [ ] Шаг 4: `NARDY_STRENGTH=1 check.ps1 -Incremental`, коммит и push в `main`.
- [ ] Шаг 5: дождаться зелёных CI и Release, проверить стабильный релиз `v0.2.1` (не prerelease, Latest), скачать ассеты, сверить `update.json` и SHA-256.
- [ ] Шаг 6: на телефоне `WKUYD22914002755` (установлен `0.2-preview.29`) проверить баннер обновления `0.2.1`, установку через приложение, отсутствие баннера и «свежую версию» после установки, игру и полноэкранный режим; отметить выполнение в спеке/плане 34–35, коммит документации `[skip ci]`.
