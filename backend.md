# backend.md — правила кода на C#/.NET

> **Стек:** .NET 8 (LTS), C# 12, `net8.0`; мобильные головы — `net8.0-android`, `net8.0-ios`.
> **UI:** Avalonia UI 11.x + SkiaSharp (кроссплатформенно, включая мобильные) **или**
> .NET MAUI 8 (если выбрана MAUI). Рекомендация — Avalonia: единый XAML, Skia для доски.
> **Данные:** офлайн, без БД. Настройки и партии — JSON / SGF.
> **Тесты:** xUnit 2.9.x; время — `FakeTimeProvider`.

---

## 1. Слои
Nardy.Core ← System.*
Nardy.AI ← Core
Nardy.Problems ← Core, AI
Nardy.AI.Onnx ← Core, AI, ONNX Runtime
Nardy.App ← Core, AI, Problems, UI-фреймворк, SkiaSharp, логирование
головы Desktop/Android/iOS ← App, AI.Onnx

- **Core** — правила, доска, кубики, подсчёт, SGF без файлового IO.
- **AI** — выбор хода, оценка позиции (порт).
- **Problems** — задачи, уроки.
- **App** — виды, модели представления, сервисы, хранение.

**Правило:** слой не ссылается на слой выше себя. Нарушение — критический дефект.

---

## 2. Базовые типы

- `Point`, `Move`, `Dice`, `Score` — `readonly record struct`.
- `PlayerColor`, `GameStatus`, `DifficultyLevel`, `NardyVariant` — `Enumeration`,
  не `enum`. Поиск — `FromId<T>`, `FromName<T>`.
- `default(Point)` — валидная точка, не «нет значения».
- `Move` создаётся фабриками `Move.Play`, `Move.Pass`, `Move.BarEntry`, `Move.BearOff`.

---

## 3. Ошибки

- Ожидаемый отказ — `Result` / `Result<T>` (нелегальный ход, «заперт», файл не найден).
- `DomainException` — только нарушение инварианта (отрицательный размер, рассинхрон).
- `catch` без обработки запрещён: либо `Result`, либо лог и пересообщение.
- Тексты ошибок — на русском и пригодны для показа.

---

## 4. Стиль

- `sealed` на всём, что не предназначено для наследования.
- File-scoped namespace. У `Core`, `AI`, `Problems`, `AI.Onnx` — одно пространство имён
  на проект. В `App` namespace повторяет папку.
- Отступ — 4 пробела, скобки Allman; приватные поля — `_camelCase`.
- Проверки входа — `ArgumentNullException.ThrowIfNull`,
  `ArgumentOutOfRangeException.ThrowIfNegativeOrZero`.
- Наружу — `IReadOnlyList<T>` через `.AsReadOnly()`.
- `async` — только в `App` и головах. `Core` и `AI` синхронные.
- `CancellationToken` — параметр `cancellationToken` у любого ожидания.

---

## 5. Документация

- XML-доки на русском у каждого публичного типа и члена.
- `GenerateDocumentationFile` включён, предупреждения — ошибки (CS1591 ломает сборку).
- Комментарии объясняют **почему**: ограничение, регрессию, решение.

---

## 6. Интерфейс (Avalonia / MAUI)

- Вид не хранит состояние игры и не считает правила. Это делает `Core`.
- UI-поток один: тяжёлая работа (ход AI) уходит с потока (`Task.Run`),
  результат публикуется через `Dispatcher.UIThread.Post`.
- Привязки скомпилированные (`x:DataType`), `INotifyPropertyChanged` вручную.
- `CommunityToolkit.Mvvm` — только по решению `D-xxx`.

---

## 7. Время и случайность

- Только `TimeProvider`: `DateTime.Now`, `Stopwatch` запрещены.
- `Random` приходит снаружи: `MctsMoveSelector` получает конструктором.
- AI детерминирован при фиксированном seed.

---

## 8. Тесты

- xUnit. Имена на русском: `Ход_в_пункт_с_двумя_шашками_противника_в_коротких_нардах_запрещён`.
- Один тест — одно утверждение; исключение — проверка состояния.
- Неуспешные сценарии обязательны: занятый пункт, «заперт», отсутствие ходов.
- Тесты AI детерминированы (seed). Матч AI vs AI — не менее 10 партий.
- Архитектурные тесты: `LayerBoundaryTests`, `NamespaceConventionTests`.

---

## 9. Пакеты

- Версии — только в `Directory.Packages.props` (Central Package Management).
- Новый пакет — правка `PROJECT.md` и решение `D-xxx` в `DECISIONS.md`.
- `Moq`, `Avalonia.Headless`, `CommunityToolkit.Mvvm` — только по решению.

---

## 10. Стоп-лист

`async void` · `.Result` / `.Wait()` · `catch` без лога · `DateTime.Now` вместо `TimeProvider` ·
`new Random()` без seed в `AI` · логи в `Core` и `AI` · `enum` для `PlayerColor`, `GameStatus`,
`DifficultyLevel`, `NardyVariant` · `int[,]` для доски · `List<T>` из публичного API ·
публичные поля · магические строки и числа · UI-фреймворк в `Core`/`AI` · правила в виде ·
сервис-локатор в модели представления · пакет не из `PROJECT.md` · правка теста, чтобы он позеленел.