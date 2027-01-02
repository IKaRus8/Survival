---
id: SURV-10
title: Перевести общие системы Survival на IkarGamesCore и убрать дубли
status: Done
assignee: []
created_date: '2026-12-30T20:15:00Z'
updated_date: '2027-01-02T11:31:00Z'
labels: []
dependencies:
  - SURV-3
references:
  - https://github.com/IKaRus8/IkarGamesCore/tree/v2.0.0
  - Packages/manifest.json
  - Packages/packages-lock.json
  - Assets/Scripts/Logic/Installers/ProjectContextInstaller.cs
  - Assets/Scripts/Logic/Services/Level/LevelPrefabCache.cs
  - Assets/Scripts/Logic/Presenters/SettingsPopupPresenter.cs
  - Assets/Scripts/Logic/Providers/Level/Projectiles/ProjectilesProvider.cs
  - Assets/Scripts/Logic/Services/Level/OrbSystem.cs
  - Assets/Scripts/Logic/Services/Level/Hero/HeroAttackService.cs
  - Assets/Scripts/Logic/Installers/DefendLevelInstaller.cs
  - https://github.com/IKaRus8/Survival/pull/14
documentation:
  - docs/project-architecture.md
priority: high
type: Chore
ordinal: 3500
---

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Загрузка ресурсов, окна, события боя и пул снарядов переведены на IkarGamesCore. При отказе окна игра записывает ошибку и сразу возвращает игрока в меню без сообщения и повторных запросов. В Unity прошли 34 из 34 тестов. https://github.com/IKaRus8/Survival/pull/14
<!-- SECTION:FINAL_SUMMARY:END -->
