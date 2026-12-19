# План этапа 21: «Десктоп-про»

Спека: docs/superpowers/specs/21-desktop-pro-spec.md. Решение: D-028. Основание: дорожная карта спеки 17, §2.

## Журнал ходов

- [x] A. Красные тесты `MoveLogTests`: запись ходов человека и соперника одной строкой на ход, нотация `Move.ToString()`, сквозная нумерация, пропуск, отмена хода очищает набранные шаги, победный шаг попадает в журнал, новая партия очищает журнал, `HasMoveLog`, `LoadPosition` очищает.
- [x] B. `ViewModels/MainViewModel.MoveLog.cs`: `MoveLog`, `HasMoveLog`, накопление шагов человека и запись в `EndTurn`/пропуск/победа, запись плана ИИ в `ApplyAiPlan`, очистка в `PrepareGame`/`Undo`/`LoadPosition`, уведомления свойств.

## Перетаскивание шашек

- [x] C. Красные тесты `BoardDragTests`: порог, начало только на выбранной шашке или баре, цель на отпускании через `BoardLayout.HitTest`, отпускание мимо доски, сброс.
- [x] D. `Controls/BoardDrag.cs` (`BoardDrag`, `DragPreview`), `BoardPainter.Paint` — отрисовка перетаскиваемой шашки.
- [x] E. `BoardView`: `OnPointerPressed`/`OnPointerMoved`/`OnPointerReleased`/`OnPointerCaptureLost`, захват указателя, `BoardDrawOperation` с `DragPreview`.

## Раскладка и вид

- [x] F. `GameScreen.axaml`: `Grid x:Name="Rail"`, карточка `MoveLogCard` («Ходы», `ItemsControl ItemsSource="{Binding MoveLog}"` с переносом строк, пустая подсказка, `ScrollViewer`), перенос `ActionBar` внутрь `Rail`; `GameScreen.axaml.cs`: `ArrangeWide`/`ArrangePortrait` для `Rail` и журнала; токены в `LayoutTests`.
- [x] F2. Починка по итогам живой проверки: `MoveLog` — стабильный `ObservableCollection<string>` (новый экземпляр на каждое `OnPropertyChanged` ронял Avalonia в `ItemCollection.SetSource`); шаблон строки журнала с `TextWrapping="Wrap"` — строки не обрезаются в узкой полосе.

## Запоминание окна

- [x] G. Красные тесты `WindowPlacementTests`: `Fit` (минимум, прижатие к рабочей области, центрирование, масштаб), флаг `Maximized`; `WindowPlacementStore` — файл, отсутствие/порча, атомарная запись без `.tmp`, занятый файл.
- [x] H. `Services/WindowPlacement.cs`, `IWindowPlacementStore.cs`, `MemoryWindowPlacementStore.cs`, `WindowPlacementStore.cs`, `WindowPlacementStoreLog.cs`; `AppComposition` — хранилище в контейнере и в `NardyApplication`; Desktop `Program.cs` — `window.json`; `NardyApplication.axaml.cs` — восстановление и сохранение окна, выбор экрана по сохранённой точке (на машине два монитора).

## Документы и проверка

- [x] G2. D-028 в `DECISIONS.md`, раздел в `docs/05-development.md`.
- [x] V1. `dotnet build NardyEngine.sln --no-restore -m:1`: 0 ошибок, 0 предупреждений.
- [x] V2. `dotnet test` по отдельности: `Nardy.App.Tests` — 509 пройдено (5 с); `Nardy.Tests` — без изменений в Core, прогон этапа 20: 530 пройдено / 6 пропущено.
- [x] V3. `--smoke` → `SMOKE: OK`; `--render` светлая (`artifacts/stage21-render-light.png`) и тёмная (`stage21-render-dark.png`).
- [x] V4. Desktop: в широкой раскладке (окно 1280×800) видны «Ходы» и строки «1. Белые: 24/18 (6), 13/8 (5)», «2. Чёрные: 12/18 (6), 18/19 (1)» (UIA-дерево и снимок); перетаскивание мышью 24→18 и 13→8 доводит ход (пипсы 167→161→156, «Закончить ход»); окно открылось в сохранённых `80,60,1280×800` (rect 80,60,1376,899) и сохранило положение при закрытии. Android: Release APK офлайн-источником, подписан проектным ключом (18:18…), `adb install -r` — Success на WKUYD22914002755, приложение открыло партию, `logcat -b crash` пуст.
- [x] V5. Коммит `feat(app): этап 21 — …`, `git log --oneline -3`.

## Риски

- R1. Перетаскивание переиспользует клик доски (`LocationCommand`): поведение хода не меняется, но клик с мелкой дрожью указателя до 8 dp остаётся кликом.
- R2. Запоминание окна зависит от рабочей области экрана и масштаба; при нескольких мониторах экран выбирается по сохранённой точке окна; при отсутствии экрана или ошибке файла окно открывается по умолчанию.
- R3. Журнал ходов растёт на всю партию; строки короткие и переносятся, список прокручивается.
