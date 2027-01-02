---
id: SURV-4
title: Привязать таймер, паузу и ресурсы к попытке
status: Done
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T11:50:00Z'
labels: []
dependencies:
  - SURV-3
  - SURV-10
references:
  - Assets/Scripts/Logic/Services/Level/LevelTimer.cs
  - Assets/Scripts/Logic/Services/Level/PauseService.cs
  - Assets/Scripts/Logic/Services/SceneLoader.cs
  - Assets/Scripts/Logic/Services/Level/LevelPrefabCache.cs
  - Assets/Scripts/Editor/SurvivalBattlePlayModeTests.cs
  - Assets/Scripts/UI/View/LevelTimerView.cs
  - Assets/Scripts/Editor/SurvivalScenePlayModeTests.cs
  - Assets/Scripts/Editor/SurvivalDeferredActionTests.cs
  - Assets/Scripts/Editor/LevelTimerTests.cs
  - https://github.com/IKaRus8/Survival/pull/15
documentation:
  - docs/project-architecture.md
priority: high
type: Chore
ordinal: 4000
---

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Каждая попытка получила свой таймер на 120 секунд. Settings сохраняет точный остаток до Resume. Проверены повторный вход, завершение отложенных действий и освобождение дескрипторов после выхода и при ошибке загрузки. В Unity прошли 45 из 45 тестов. https://github.com/IKaRus8/Survival/pull/15
<!-- SECTION:FINAL_SUMMARY:END -->
