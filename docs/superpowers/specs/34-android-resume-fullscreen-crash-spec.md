# Этап 34: возврат из фона на Android — полноэкранный режим и краш поверхности — спека

**Статус:** выполнено на устройстве (24.12.2026), ожидает CI/CD-релиза.

**Задача.** На Android после сворачивания игры, блокировки экрана или шторки уведомлений системная строка остаётся поверх верхней части игры (полноэкранный режим не возвращается), а после возврата в партию приложение падает через пару ходов.

**Причина (по логам устройства `WKUYD22914002755` и исходникам Avalonia 11.3.23).**
1. Полноэкранный режим не восстанавливается после фона: `MainActivity` применял устаревшие `SystemUiFlags` только в `OnCreate`/`OnConfigurationChanged`/смене экрана. При пересоздании вида Avalonia создаёт новый `AndroidInsetsManager` и при показе вида (`AvaloniaView.OnVisibilityChanged` → `ApplyStatusBarState`) вызывает `WindowInsetsControllerCompat.Show(statusBars | navBars)`, перебивая флаги; повторная установка тех же `SystemUiFlags` — no-op. Дополнительно `ApplyStatusBarState` вызывается в `AvaloniaActivity.OnResume` (`_view.OnVisibilityChanged(true)`).
2. Нативный краш `Fatal signal 6 (SIGABRT): 'decStrong() called on ... too many times'` в `ANativeWindow_fromSurface` — известный баг Avalonia 11.3 Android (issue #18995, исправлен в PR #19045 и #21816 уже в 12.x): после возврата из фона `SurfaceView` получает новый `ANativeWindow`, а `EglGlPlatformSurface.RenderTarget._handle` объявлен `readonly` и не обновляется. Условие `_handle != _info.Handle` становится истинным навсегда: каждый кадр EGL-поверхность пересоздаётся и `ANativeWindow_fromSurface` вызывается без освобождения ссылок → падение после нескольких кадров анимации (ходов).
3. Дополнительно: лог падения 23.12 показывает `InvalidOperationException: The control Nardy.App.Views.GameScreen ... already has a visual parent ContentPresenter` в `AvaloniaMainActivity.InitializeAvaloniaView` при повторном `OnCreate` (issue #17943) — активность запускается в стандартном режиме и не переживает часть изменений конфигурации.

**Решение.**
- `MainActivity` получает `LaunchMode = LaunchMode.SingleInstance` и расширенный `ConfigurationChanges` (ScreenLayout, SmallestScreenSize, Density, Keyboard/KeyboardHidden, Navigation, LayoutDirection, FontScale, Locale, Touchscreen) — исключает дубли активности и лишние пересоздания.
- После `OnStop` при следующем `OnResume` активность пересоздаётся через `Recreate()`, если она не завершается и не меняет конфигурацию. Новый `AvaloniaView`/`TopLevelImpl`/`EglGlPlatformSurface.RenderTarget` создаётся с актуальным `ANativeWindow` — обходится баг `_handle`. Состояние партии, экран и настройки живут в `MainViewModel` и `GameScreen` внутри `SingleViewLifetime`, переживают пересоздание активности; старый вид отцепляется в `AvaloniaActivity.OnDestroy`.
- Ссылка на модель представления и текущую активность в `MainActivity` — статические (`s_viewModel`, `s_currentActivity`), чтобы пересозданная активность снова подписалась на `PropertyChanged`, применяла ориентацию/полноэкранный режим и `AndroidLinkSharer` получал живую активность.
- Полноэкранный режим восстанавливается в `OnResume` (после обычного запуска/возврата без пересоздания) и в `OnWindowFocusChanged(true)` — после шторки уведомлений, диалогов и разблокировки; цвета системных панелей применяются там же.
- `ApplyFullscreen` переведён на `WindowCompat`/`WindowInsetsControllerCompat` (`SetDecorFitsSystemWindows(window, !fullscreen)`, `Hide`/`Show` статус-бара и навигации, `BehaviorShowTransientBarsBySwipe` в арене) и синхронизируется с `IInsetsManager` Avalonia (`TopLevel.GetTopLevel(AvaloniaView.Content)?.InsetsManager.IsSystemBarVisible = !fullscreen`): тогда `ApplyStatusBarState()` скрывает панели в арене, а не показывает их. Если `IInsetsManager` недоступен — запасной путь через `WindowCompat.GetInsetsController`.
- Тесты: `LayoutTests` — проверка `Android_арена_открывается_на_полный_экран` обновлена на `WindowCompat`/`WindowInsetsControllerCompat`/`IsSystemBarVisible` (без `decor.SystemUiFlags`), новая проверка `Android_возвращает_полный_экран_и_пересоздаёт_активность_после_фона` (токены `OnResume`, `OnWindowFocusChanged`, `OnStop`, `Recreate()`, `LaunchMode.SingleInstance`, `ConfigChanges.ScreenLayout`, `ConfigChanges.SmallestScreenSize`).
- Запись D-040 в `DECISIONS.md`, обновление плана этапа 34.

**Проверка на устройстве (локальный Release APK, versionCode 31, подпись постоянным ключом).**
- Сворачивание «Домой» → возврат: партия сохранилась, строка состояния и навигация скрыты (`Requested visibility: ITYPE_STATUS_BAR: invisible`, `InsetsSource ITYPE_STATUS_BAR visible=false`).
- Уход на рабочий стол (BACK → launcher → возврат): полноэкранный режим восстановлен.
- Блокировка экрана (POWER → WAKEUP → dismiss-keyguard): полноэкранный режим восстановлен, партия на месте.
- Шторка уведомлений (`cmd statusbar expand-notifications` → `collapse`): фокус вернулся в `MainActivity`, полноэкранный режим восстановлен.
- После возврата сыграны два полных хода с ответами ИИ (дубль 2: 19→21 ×2, 12→14 ×2; затем 14→18, 17→18): процесс `12592` жив, `logcat -b crash` пуст, нативный `decStrong`/`ANativeWindow_fromSurface` не появляется.
