---
id: SURV-7
title: Выстроить границы сборок и инфраструктуры Survival
status: Done
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T15:15:00Z'
labels: []
dependencies:
  - SURV-6
references:
  - Assets/Scripts/Logic/Installers/ProjectContextInstaller.cs
  - Assets/Scripts/Logic/Installers/CommonLevelInstaller.cs
  - Assets/Scripts/Logic/Services/Input/MobileInput.cs
  - Assets/Scripts/UI/Input/FloatingJoystick.cs
  - https://github.com/IKaRus8/Survival/pull/18
documentation:
  - docs/project-architecture.md
priority: medium
type: Chore
ordinal: 7000
---

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Разделены сборки Survival и Survival.Editor. Проверены ввод, привязки сцен и Addressables. В Unity прошли все 6 выбранных тестов. https://github.com/IKaRus8/Survival/pull/18
<!-- SECTION:FINAL_SUMMARY:END -->
