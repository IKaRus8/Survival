---
id: SURV-8
title: Перевести UI и презентеры на типизированные команды
status: Done
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T16:19:00Z'
labels: []
dependencies:
  - SURV-7
references:
  - Assets/Scripts/Logic/Presenters/SettingsPopupPresenter.cs
  - Assets/Scripts/Logic/Presenters/GameEndedPopupPresenter.cs
  - Assets/Scripts/UI/Popups/SettingsPopup.cs
  - Assets/Scripts/UI/Popups/GameEndedPopup.cs
  - Assets/AddressableAssetsData/AssetGroups/LevelUI.asset
  - https://github.com/IKaRus8/Survival/pull/19
documentation:
  - docs/project-architecture.md
priority: medium
type: Chore
ordinal: 8000
---

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Кнопки передают типизированные команды через презентеры. HUD привязан к текущей попытке, окно показывает Victory или Defeat. В Unity прошли 22 теста. https://github.com/IKaRus8/Survival/pull/19
<!-- SECTION:FINAL_SUMMARY:END -->
