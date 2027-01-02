---
id: SURV-5
title: Разграничить Heroes, Enemies и Combat и проверить пул
status: Done
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T13:50:00Z'
labels: []
dependencies:
  - SURV-4
references:
  - Assets/Scripts/Logic/Providers/Level/Enemies/EnemyProvider.cs
  - Assets/Scripts/Logic/Services/Level/Hero/HeroAttackService.cs
  - Assets/Scripts/Logic/Unity/Projectiles/Projectile.cs
  - Assets/Scripts/Logic/Providers/Level/Projectiles/ProjectilesProvider.cs
  - Assets/Scripts/Features/Combat/Interfaces/ICombat.cs
  - Assets/Scripts/Features/Combat/Services/CombatService.cs
  - https://github.com/IKaRus8/Survival/pull/16
documentation:
  - docs/project-architecture.md
priority: high
type: Chore
ordinal: 5000
---

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Разделены контракты героя, врагов и боя. Атаки учитывают смену и повторное появление цели. Снаряд возвращается в пул один раз при попадании или истечении трёх секунд. В Unity прошли 27 из 27 выбранных тестов. https://github.com/IKaRus8/Survival/pull/16
<!-- SECTION:FINAL_SUMMARY:END -->
