# Спека 21: «Десктоп-про» — журнал ходов, перетаскивание шашек, запоминание окна

Дата: 19.12.2026. Основание: дорожная карта спеки 17 (§2, строка «21 | Десктоп-про»), поручение владельца «продолжай автономно все этапы: 19, 20, 21, 22» (19.12.2026, 09:49). Решение: D-028.

## 1. Цель

Дать настольной игре то, что отличает профессиональную программу: журнал ходов в боковой панели широкой раскладки, перетаскивание шашек мышью и запоминание положения окна между запусками. Правила, сила ИИ, подписи D-019 и слои `Core`, `AI`, `Problems`, `AI.Onnx` не меняются.

## 2. Журнал ходов

1. `MainViewModel.MoveLog` (`IReadOnlyList<string>`) и `HasMoveLog`: строки «1. Белые: 13/7 (6), 8/3 (5)»; нотация — `Move.ToString()` (`13/7 (6)`, `бар/22 (3)`, `6/выброс (6)`, `пропуск`). Одна запись на ход стороны, номер сквозной с единицы.
2. Запись хода человека: при «Закончить ход» (`EndTurn`), при пропуске с передачей очереди и при победном шаге. «Отмена хода» запись не оставляет и очищает набранные шаги хода. Запись хода соперника: все шаги плана (`ApplyAiPlan`) одной записью. Новая партия (`PrepareGame`) и `LoadPosition` журнал очищают.
3. Вид: карточка `MoveLogCard` с заголовком «Ходы» и списком `ItemsControl ItemsSource="{Binding MoveLog}"` в `ScrollViewer`; пустая подсказка «Ходов пока нет.» при `!HasMoveLog`. В широкой раскладке карточка стоит в полосе действий над плавающей панелью; в портрете скрыта.
4. Раскладка: общий контейнер `Grid x:Name="Rail"`. Широкая раскладка — `Rail` в строке 1 колонки `ArenaActionRailWidth`, внутри строки `*,Auto`: журнал, затем плавающая панель действий. Портрет — `Rail` в строке 3 арены на всю ширину, журнал скрыт, панель действий по центру. Доска и `GameLayout.ArenaBoardArea` не меняются.

## 3. Перетаскивание шашек

1. `Controls/BoardDrag.cs` — чистый жест без Avalonia: порог сдвига 8 dp; перетаскивание начинается только если нажатие пришлось на выбранную шашку (`SelectedPoint`) или выбранный бар (`BarSelected`). Методы: `Press(hit, x, y, snapshot)` → возможно ли перетаскивание; `Move(x, y)` → после порога `IsActive`; `Release(x, y, layout)` → `BoardHit?` цели под отпусканием (`null`, если перетаскивания не было); `Reset()`. Координаты — в DIP области доски.
2. `BoardView`: `OnPointerPressed` — как раньше вызывает `LocationCommand` (клик: бросок, выбор, ход) и запоминает нажатие; `OnPointerMoved` двигает жест; `OnPointerReleased` — при перетаскивании вызывает `LocationCommand` с целью под точкой; `OnPointerCaptureLost` и отсоединение — сброс. Указатель захватывается (`e.Pointer.Capture(this)`) на время жеста.
3. `BoardPainter.Paint` получает необязательный `DragPreview? dragPreview` (запись в `Controls/BoardDrag.cs`): поднятая шашка цвета человека (`HumanIsWhite`) над пальцем/курсором, радиус +6 %, lift как в полёте. `BoardView.Render` передаёт его при активном перетаскивании.
4. Логика хода прежняя: отпускание над допустимой целью проходит ту же ветку `BoardClickCommand` (`FindRoute` → `PlaySteps`); отпускание мимо или без сдвига ничего не меняет (выделение остаётся как после клика).

## 4. Запоминание окна Desktop

1. `Services/WindowPlacement.cs`: `sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool Maximized)`. Минимум окна 860×560 dp. Метод `Fit(double areaLeft, double areaTop, double areaWidthPx, double areaHeightPx, double scaling, double minWidth, double minHeight)` возвращает подогнанное положение: слишком маленький размер поднимается до минимума, координаты вне рабочей области прижимаются внутрь, `NaN` в координатах центрирует окно. Положение (`Left`, `Top`) — пиксели экрана, размер (`Width`, `Height`) — DIP, как в Avalonia.
2. Хранилище: `IWindowPlacementStore` (`Result<WindowPlacement> Load()`, `Result Save(WindowPlacement placement)`), `MemoryWindowPlacementStore` (по умолчанию в `AppComposition`), `WindowPlacementStore` — JSON-файл `window.json` рядом с `settings.json` (атомарная запись через `.tmp`, ошибки — в журнал через `WindowPlacementStoreLog`, EventId 40–41, как у `SettingsStore`).
3. Desktop `Program.cs` регистрирует `WindowPlacementStore` с путём `%APPDATA%\NardyEngine\window.json`. `NardyApplication` (классический desktop-lifetime, `ISingleViewApplicationLifetime` не трогается) при создании `MainWindow` применяет сохранённое положение, размер и максимизацию, а при закрытии сохраняет: в обычном состоянии — текущие границы, в максимизированном — последние обычные границы и `Maximized = true`.
4. Нет файла или ошибка — окно открывается как раньше (`MainWindow`: 1180×720).

## 5. Ограничения

- `Core`, `AI`, `Problems`, `AI.Onnx` не меняются; пакеты не добавляются; `Avalonia.Headless` не вводится.
- Вид не хранит состояние игры и не считает правила (backend.md §6): журнал и жест — в модели представления и чистых классах `Controls`.
- Время — через `TimeProvider`; логи — `[LoggerMessage]`; цвета — через `BoardPalette`/`ThemeBrushes`.
- TDD: сначала красные тесты (`MoveLogTests`, `BoardDragTests`, `WindowPlacementTests`, токены `LayoutTests`), затем код; старые тесты не подгоняются.

## 6. Проверка

1. Сборка решения без ошибок и предупреждений; `Nardy.App.Tests` и `Nardy.Tests` зелёные (по отдельности — см. план 20 V2).
2. `--smoke` — `SMOKE: OK`; `--render` светлая и тёмная.
3. Desktop: снимок широкой арены с журналом ходов (после нескольких ходов), перетаскивание шашки мышью доводит ход до цели, окно открывается в сохранённом положении (проверка `GetWindowRect` по записанному `window.json`).
4. Android: Release APK собирается и запускается без падений (журнал в портрете скрыт, жесты не ломают тап).
