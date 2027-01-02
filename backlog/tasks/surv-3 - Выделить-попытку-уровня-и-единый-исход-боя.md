---
id: SURV-3
title: Выделить попытку уровня и единый исход боя
status: Done
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T08:22:00Z'
labels: []
dependencies:
  - SURV-1
  - SURV-2
references:
  - Assets/Scripts/Logic/Services/Level/LevelLoader.cs
  - Assets/Scripts/Logic/Services/Level/LevelTimer.cs
  - >-
    Assets/Scripts/Logic/Services/Level/Survival/Hero/SurvivalLevelHeroDeathObserver.cs
  - Assets/Scripts/Features/Battle/Services/BattleRun.cs
  - Assets/Scripts/Features/Levels/Data/Models/LevelRunSpec.cs
  - https://github.com/IKaRus8/Survival/pull/13
documentation:
  - docs/project-architecture.md
priority: high
type: Chore
ordinal: 3000
---

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Каждая попытка Survival получила свои параметры и один исход. Смерть в кадре истечения означает поражение. Повторные сигналы не открывают второе окно и не влияют на следующий запуск. Прошли 17 тестов Unity. https://github.com/IKaRus8/Survival/pull/13
<!-- SECTION:FINAL_SUMMARY:END -->
