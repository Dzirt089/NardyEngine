# План этапа 18 — «Наставник»

Спека: docs/superpowers/specs/18-mentor-spec.md.

- [x] A. Красные тесты `MentorTests` (16): перебор, лучший ход, градации, подсказка в ViewModel, оценка после «Закончить ход», чистая строка панели. Красные: CS0246 (нет типов). Поправлено в самом новом тесте: бросок 6-5 в начальной позиции даёт одну итоговую позицию, взят 3-1 (12 вариантов).
- [x] B. `Services/MoveMentor.cs`: `TurnOption`, `MoveGrade`, `TurnReview`, `MoveMentor.EnumerateTurns/BestTurn/Review/Grade`, `MentorEvaluator.For`.
- [x] C. `ViewModels/MainViewModel.Mentor.cs`: `HintCommand`, `CanHint`, `ReviewText`, `MistakeLog`, `MentorSummaryText`, `ActionNoteText`. Оценка хода публикуется вместе с ходом соперника одной публикацией диспетчера.
- [x] D. `BoardSnapshot.HintArrows`, `HintArrow`, `BoardPalette.Hint`, стрелки в `BoardPainter`.
- [x] E. GameScreen: кнопка «Подсказка», строка панели по `ActionNoteText`; DetailsSheet: журнал наставника; карточка итога: счётчик.
- [x] V1. Сборка решения: 0 ошибок, 0 предупреждений.
- [x] V2. Тесты App: 429/429.
- [x] V3. `--smoke` OK, `--render` светлая и тёмная OK.
- [x] V4. Снимок окна: подсказка со стрелкой 8→3 и строкой «Подсказка: 6/3 (3), 8/3 (5).».
- [x] V5. Android: Release APK собран (офлайн, D-024) и установлен на планшет GYGYD23C25207390, запуск без падений (logcat -b crash пуст).
- [x] F. D-025, раздел в docs/05-development.md, коммит.

Открыто: закрыто 19.12.2026: стрелки в один пункт по одной линии изгибаются по-разному (`ArrowBends`, этап 20); на телефон WKUYD22914002755 APK установлен (проектный ключ подписи, этапы 19–20); Core-тесты перезапущены при проверке этапа 20 — `Nardy.Tests` 530 пройдено / 6 пропущено.
