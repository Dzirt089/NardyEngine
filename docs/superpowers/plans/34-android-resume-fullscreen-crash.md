# Этап 34: возврат из фона на Android — план

**Spec:** `docs/superpowers/specs/34-android-resume-fullscreen-crash-spec.md`

- [x] Шаг 1: `MainActivity` — `LaunchMode.SingleInstance`, расширенный `ConfigurationChanges`, статические `s_viewModel`/`s_currentActivity`, подписка в `OnCreate`/`OnDestroy`.
- [x] Шаг 2: `OnStop`/`OnResume`/`OnWindowFocusChanged` — `Recreate()` после фона, восстановление `ApplySystemBarColor`/`ApplyFullscreen`; `ApplyFullscreen` переведён на `WindowCompat`/`WindowInsetsControllerCompat` с синхронизацией `IInsetsManager.IsSystemBarVisible` (иначе `AndroidInsetsManager.ApplyStatusBarState` показывает панели после пересоздания вида).
- [x] Шаг 3: тесты `LayoutTests`, запись D-040 в `DECISIONS.md`.
- [x] Шаг 4: `check.ps1`, сборка Release APK, установка на телефон, проверка сворачивания/блокировки/шторки и партии без краша (локальный APK vCode 31: все сценарии пройдены, `logcat -b crash` пуст).
- [x] Шаг 5: коммит, push, CI/CD зелёный, новый релиз, скачивание и проверка APK на телефоне. Предварительный Release #29 (`v0.2-preview.29`) отменён при переходе на стабильные релизы (этап 35); исправление этапа 34 вошло в стабильный `v0.2.1` (Release #30, `versionCode 30`); обновление с `0.2-preview.29` на `0.2.1` через приложение проверено на `WKUYD22914002755`.
