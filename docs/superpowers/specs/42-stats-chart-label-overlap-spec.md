# Этап 42: подписи столбчатой диаграммы статистики без наложения на полосы — спека

**Статус:** в работе (25.12.2026).

**Задача.** В блоке статистики «Против уровней ИИ» подписи уровней («III разряд / Начинающий» и т. п.) выходят за отведённую колонку и накладываются на полосу графика.

**Решение.**
1. `StatsBarChart`: ширина колонки подписей `labelWidth = Clamp(width * 0.45, 80, 200)`; подпись рисуется с `MaxTextWidth = labelWidth - 8`, `MaxLineCount = 1`, `Trimming = CharacterEllipsis`, поэтому длинный текст обрезается многоточием и не заходит на полосу.
2. `StatsView.axaml`: высота диаграммы «Против уровней ИИ» увеличена до 220 для 9 уровней.
3. Тест раскладки проверяет наличие ограничений текста; версия `0.2.6`, полная проверка, коммит/push, CI/Release.

**Результаты (25.12.2026).** `StatsBarChart.cs`: `labelWidth = Math.Clamp(width * 0.45, 80, 200)`, `MaxTextWidth = labelWidth - 8`, `MaxLineCount = 1`, `Trimming = TextTrimming.CharacterEllipsis`; `StatsView.axaml`: высота диаграммы «Против уровней ИИ» 220. Тест `LayoutTests.Диаграмма_статистики_обрезает_длинные_подписи_и_не_накладывает_их_на_полосы`. Сборка 0 ошибок/0 предупреждений; `Nardy.Tests` — 557/559 (2 пропуска `short.onnx`), `Nardy.App.Tests` — 783/783, `SMOKE: OK`, `RENDER` 1100×660; «ПРОВЕРКА ПРОЙДЕНА».
- Релиз 25.12.2026: версия `0.2.6`; коммит `896c073` в `main`, CI run `51843391851` — success (Linux, Windows, Android), Release run `51843391877` — success (run 35); опубликован `v0.2.6` (Latest, не prerelease): `latest/update.json` — `0.2.6`/`v0.2.6`, commit `896c073…`, 5 платформ; APK `versionName 0.2.6`, `versionCode 35`, SHA-256 `a1853290…94776`; все ассеты, `.asc` и `nardy-release-key.asc` на месте.
