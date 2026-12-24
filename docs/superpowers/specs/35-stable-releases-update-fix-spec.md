# Этап 35: исправление ложного обновления и переход на стабильные релизы — спека

**Статус:** выполнено (24.12.2026).

**Задача.** Владелец сообщил: «игра видит новое обновление каждый раз, при скачивании говорится о том, что версия новее уже стоит. Исправь. И давай уже стабильные релизы выпускать, а не пре-релизы».

**Причина (по коду обновлений и релизному workflow).**
1. Приложение сравнивает SemVer-строки: `UpdateChecker` берёт `AppVersion.Current` из `AssemblyInformationalVersion` сборки `Nardy.App` (`0.2-preview.29`) и `manifest.Version` из `latest/update.json` (`0.2.0`), и по SemVer `0.2.0 > 0.2-preview.29` (стабильная версия больше prerelease).
2. `latest/update.json` обновлялся только стабильными релизами (`v0.2.0`, APK `versionCode 20`), а установленный на телефоне `0.2-preview.29` имеет `versionCode 29` (push в `main` выпускал preview `0.2-preview.<run>` с `versionCode = GITHUB_RUN_NUMBER`).
3. Скачанный APK `0.2.0` с `versionCode 20` Android-установщик отклоняет как понижение версии поверх `versionCode 29` («версия новее уже стоит»); при каждом запуске `CheckUpdatesOnStartAsync` снова видит `0.2.0` новее и показывает баннер.

**Решение.**
- Push в `main` больше не выпускает preview: job `version` в `.github/workflows/release.yml` находит в `origin` последний стабильный тег `vX.Y.Z` и увеличивает patch (`v0.2.0` → `0.2.1`), тег `vX.Y.(Z+1)` создаёт job `release` при создании GitHub Release. Все продуктовые релизы создаются с `--latest` (без `--prerelease`), `latest/update.json` обновляется каждым релизом.
- Ручной `workflow_dispatch` с версией принимает только стабильный формат `X.Y.Z`; триггер push тега `v*` убран, чтобы не было гонки автовыпуска с ручным тегом.
- Android: `versionName = X.Y.Z`, `versionCode = GITHUB_RUN_NUMBER`. SemVer и `versionCode` растут монотонно вместе → предложенное обновление устанавливается поверх предыдущей версии, в том числе поверх установленного `0.2-preview.29` (`0.2.1 > 0.2-preview.29`, новый `versionCode > 29`).
- Версия продукта по умолчанию поднята до `0.2.1`: `Directory.Build.props` (`VersionPrefix 0.2.1`), Android defaults (`ApplicationDisplayVersion 0.2.1`, `ApplicationVersion 2`); тесты `ProductionTests` обновлены, добавлена проверка стабильного автовыпуска.
- Документация: `docs/release-checklist.md`, `docs/05-development.md`, `README.md`, `docs/08-known-issues.md`, `docs/release-signing.md`, запись `D-041` в `DECISIONS.md`, отметки в спеке/плане 34.

**Результаты (24.12.2026).**
- `NARDY_STRENGTH=1 check.ps1 -Incremental` — 0 ошибок, «ПРОВЕРКА ПРОЙДЕНА», `SMOKE: OK`, `RENDER` 1100×660.
- Коммит `ca971c8`: CI #28 — success; Release #30 — success (все джобы, включая macOS и `release`). Опубликован стабильный `v0.2.1` (`prerelease=False`, `latest=True`); `update.json` в релизе и в `latest/update.json` — `0.2.1`/`v0.2.1`, Android-ассет `NardyEngine-v0.2.1-android.apk`; `aapt2 dump badging`: `versionName 0.2.1`, `versionCode 30`; SHA-256 APK `b43e106afa194e36e95a6302a9c3c4733b95afbe094eaeaaaf25c2b402f6eb1e` совпал с `SHA256SUMS.txt` и `update.json`.
- Телефон `WKUYD22914002755` (был `0.2-preview.29`, `versionCode 29`): после запуска появился баннер «Доступно обновление 0.2.1.» → «Скачать» → «Загрузка обновления… 100%» → «Установить» → системный установщик Huawei (запрос разрешения установки из «Нарды» и предупреждение о внешней установке) → «Установка завершена»; `dumpsys package`: `versionCode=30`, `versionName=0.2.1`. После запуска `0.2.1` баннера обновления нет; «О программе»: «Версия 0.2.1», после «Проверить обновления» — «Установлена самая свежая версия (0.2.1).»; `logcat -b crash` пуст.
- Предварительный Release #29 (`v0.2-preview.29`) отменён. Полный сценарий сворачивания/блокировки/шторки уведомлений и партии проверен на `0.2-preview.29` (тот же код приложения, коммит `42b4c29`; `ca971c8` меняет только релизный workflow, версии, тесты и документацию).
