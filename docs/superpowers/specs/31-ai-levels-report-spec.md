# Этап 31: понятный отчёт об уровнях нейросети и калибровке — спека

**Статус:** выполнено (20.12.2026).

**Задача.** Объяснить пользователю, как устроены 9 уровней ИИ в Nardy Engine, как настраивались нейросетевые уровни, как проходила калибровка силы уровней для коротких и длинных нард и какие выводы подтверждены, а какие — нет. Формат — понятный отчёт в стиле отчёта T-088 по Go Engine: «как было раньше / что сделали / как проверяли / что это значит / честные оговорки», с опорой на существующие технические отчёты, сырые CSV и код.

**Источники фактов.**
- `docs/superpowers/reports/calibration-2026-12-19-neural.md`, `calibration-2026-12-16.md`, `docs/superpowers/plans/06c-wildbg-strength.md`;
- сырые CSV в `docs/superpowers/reports/calibration-raw/` (15 файлов серий 19.12.2026: 444 партии, `unfinished=0`; исторические файлы 16.12);
- `src/Nardy.Core/Common/DifficultyLevel.cs`, `src/Nardy.AI/AiFactory.cs`, `src/Nardy.AI/NeuralMctsMoveSelector.cs`, `src/Nardy.AI.Onnx/*`;
- `models/README.md`, `tools/train-long/README.md`, `README.md`, `docs/08-known-issues.md`.

**Результат.** Новый файл отчёта `docs/reports/ai-levels-calibration.md` и README данных `docs/reports/ai-levels-calibration-data/README.md` со ссылками на существующие сырые CSV и протоколом воспроизведения. Код, правила, параметры уровней и модели не изменяются.
