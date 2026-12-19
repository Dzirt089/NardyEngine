# План этапа 19 — «Итоги и прогресс»

Спека: docs/superpowers/specs/19-progress-spec.md.

- [x] A. Красные тесты: `GameHistoryTests` (5) и `ProgressTests` (12). Красные: CS0246 (нет `IGameHistoryStore`, `GameHistoryStore`, `GameRecord`). Поправка в тесте до зелёного: `Game.Dice!.Values()` → `Game.Dice!.Value.Values()` (ошибка компиляции, не подгонка).
- [x] B. Services: `GameRecord`, `LevelTally`, `GameHistory` (предел 200, `TallyFor`), `IGameHistoryStore`, `MemoryGameHistoryStore`, `GameHistoryStore` (JSON, временный файл), `GameHistoryStoreLog`.
- [x] C. `MainViewModel.Progress.cs`: `PipHistory`, `DiceLuckText`, `LevelRecordText`, `RecentGames`, `HasRecentGames`; запись партии один раз. Конструктор получает `IGameHistoryStore` и `TimeProvider`; DI: по умолчанию память и `TimeProvider.System`, Desktop и Android — файл `history.json`.
- [x] D. `Controls/PipChart.cs`, карточка итога (график, легенда, удача кубиков), лобби (итог по уровню, «Последние партии», выравнивание разметки, `AutomationProperties.Name` у списков).
- [x] E. Android: `libonnxruntime.so` (arm64-v8a, armeabi-v7a) через `AndroidNativeLibrary`, `RuntimeIdentifiers` только ARM; тест `Android_голова_вкладывает_нативный_ONNX_Runtime`.
- [x] V1. Сборка решения: 0 ошибок, 0 предупреждений.
- [x] V2. Тесты App: 447/447 (было 429, +17 новых, +1 в SolutionLayoutTests).
- [x] V3. `--smoke` OK, `--render` светлая и тёмная OK.
- [x] V4. Снимок лобби с пробной историей: «Против этого соперника: побед 1 из 2», три строки «Последние партии» по местному времени.
- [x] V5. Android: APK с libonnxruntime.so, установлен на телефон и планшет, запуск без падений, в лобби «Модель wildbg загружена».
- [x] F. D-026, раздел в docs/05-development.md, коммит.

Открыто: карточка итога с графиком не снята на экране (до конца партии в GUI автоматически не дойти); спека и план записаны после красных тестов, а не до них.
