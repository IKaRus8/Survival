---
id: SURV-6
title: Выделить модуль Orbs и проверить его конфигурацию
status: Done
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T14:39:00Z'
labels: []
dependencies:
  - SURV-5
references:
  - Assets/Scripts/Features/Orbs/Services/OrbSystem.cs
  - Assets/Scripts/Features/Orbs/Services/OrbTaker.cs
  - Assets/Scripts/Data/GameSettings.cs
  - Assets/AddressableAssetsData/AssetGroups/LevelObjects.asset
  - https://github.com/IKaRus8/Survival/pull/17
documentation:
  - docs/project-architecture.md
priority: medium
type: Chore
ordinal: 6000
---

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Модуль Orbs проверяет настройки, создаёт и применяет лечебную сферу один раз. Завершение попытки отменяет создание и полёт. Баланс сохранён. В Unity прошли все 15 выбранных тестов. https://github.com/IKaRus8/Survival/pull/17
<!-- SECTION:FINAL_SUMMARY:END -->
