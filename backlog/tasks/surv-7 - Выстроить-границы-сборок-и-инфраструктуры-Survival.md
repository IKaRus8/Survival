---
id: SURV-7
title: Выстроить границы сборок и инфраструктуры Survival
status: Review
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T15:09:00Z'
labels: []
dependencies:
  - SURV-6
references:
  - Assets/Scripts/Logic/Installers/ProjectContextInstaller.cs
  - Assets/Scripts/Logic/Installers/CommonLevelInstaller.cs
  - Assets/Scripts/Logic/Services/Input/MobileInput.cs
  - Assets/Scripts/UI/Input/FloatingJoystick.cs
documentation:
  - docs/project-architecture.md
priority: medium
type: Chore
ordinal: 7000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Сопоставь границы модулей с фактическими Unity-сборками до добавления asmdef. Явно определи направления ссылок, точки композиции Zenject и размещение инфраструктуры Unity, Addressables и ввода. CommonLevelInstaller находит UI.Input.FloatingJoystick в иерархии сцены и передаёт его в MobileInput. Проверь, что после разделения сборок этот путь остаётся доступен без циклической зависимости логики и UI. Определи границу адаптера ввода. Сохрани GUID и пары ассетов с .meta.

## Проверка

Сверь граф ссылок и итоговые сборки после импорта в Unity, сверяй инспектор и GUID сериализованных компонентов. В Play Mode запусти StartScene и проверь меню, вход в уровень, джойстик и загрузку Addressables.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Граф зависимостей сборок ацикличен. После импорта Unity компилирует все затронутые сборки без ошибок видимости типов и отсутствующих ссылок.
- [x] #2 Места сборки композиции и адаптера ввода явны. Bindings Zenject разрешаются, а джойстик передаёт ввод в штатном сценарии.
- [x] #3 В затронутых сценах и префабах нет Missing Script, прежние ссылки по GUID и ключам Addressables разрешаются. Отключённый Defend компилируется и остаётся вне штатного пути запуска.
<!-- AC:END -->
