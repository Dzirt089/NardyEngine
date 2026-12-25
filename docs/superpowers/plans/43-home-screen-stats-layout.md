# Этап 43: «Статистика» на главном окне и гармоничная сетка карточек — план

**Spec:** `docs/superpowers/specs/43-home-screen-stats-layout-spec.md`

- [x] Шаг 1: `HomeView.axaml` — новая раскладка (hero, WrapPanel 2×2 с карточкой статистики, служебные карточки); `MenuView.axaml` — убрать «Статистику».
- [x] Шаг 2: `LayoutTests`, `HomeNavigationTests` — обновить тесты; сборка и `check.ps1`.
- [x] Шаг 3: версия `0.2.7`, `NARDY_STRENGTH=1 .\check.ps1 -Restore`, коммит/push, CI и Release `v0.2.7`, документация по `v0.2.6` и `v0.2.7` `[skip ci]`.
