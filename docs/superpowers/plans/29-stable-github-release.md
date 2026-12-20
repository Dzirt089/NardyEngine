# Этап 29: стабильный релиз v0.2.0 в GitHub Releases — план

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Шаги — чекбоксы (`- [ ]`).

**Goal:** выпустить стабильный `v0.2.0` в GitHub Releases с зелёным тестовым гейтом, строгой подписью Android/Desktop/ассетов, стабильным каналом обновлений и честной документацией.

**Spec:** `docs/superpowers/specs/29-stable-github-release-spec.md`

- [x] Шаг 0: изучить подпись и релизный процесс в Go-Engine и DnsManager, зафиксировать спеку и план.
- [x] Шаг 1: версия `0.2.0` по умолчанию (`Directory.Build.props`, Android defaults, тесты).
- [x] Шаг 2: release.yml — строгий stable-тег на main HEAD, verify-job `check.sh` с `NARDY_STRENGTH=1`, гейт publish/android/release, `--latest`.
- [x] Шаг 3: Android — обязательные секреты, `apksigner` + закреплённый SHA-256, `aapt2` версия, проверка моделей и ONNX; `.gitignore`.
- [x] Шаг 4: Windows-проверка подписи (субъект/штамп), GPG-подпись `update.json`, latest только для stable; тесты.
- [x] Шаг 5: `DesktopUpdateInstaller` только поддерживаемые платформы; тест.
- [x] Шаг 6: `docs/08-known-issues.md`, `docs/release-checklist.md`, README/store/docs/DECISIONS, честная калибровка.
- [x] Шаг 7: `check.ps1 -Incremental` с `NARDY_STRENGTH=1` — 550/552 (2 skip), 693/693, `SMOKE: OK`, `--render`; локальная Release-сборка Android 0.2.0 (versionCode 77) с постоянным ключом проверена `apksigner`/`aapt2`/составом.
- [x] Шаг 8: коммит `91e59fd`, исправление разбора отпечатка `19a4a5d`, push в `main`, тег `v0.2.0`, Release `v0.2.0` (Latest) успешен; подписи, SHA256SUMS, GPG 8/8, `latest/update.json` = 0.2.0 проверены.
- [x] Шаг 9: stable установлен на оба Android и Desktop; живые проверки Android↔Android, Desktop↔Android (пипсы 167→164), Linux-архив в WSL (`SMOKE: OK`, `--render` 1100×660), macOS codesign + smoke в CI; D-036 обновлено.
