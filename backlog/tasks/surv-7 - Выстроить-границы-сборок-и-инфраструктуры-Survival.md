---
id: SURV-7
title: Выстроить границы сборок и инфраструктуры Survival
status: ToDo
assignee: []
created_date: '2026-12-30T16:07:00Z'
labels: []
dependencies:
  - SURV-6
references:
  - Assets/Scripts/Logic/Installers/ProjectContextInstaller.cs
  - Assets/Scripts/Logic/Installers/CommonLevelInstaller.cs
  - Assets/Scripts/Logic/Services/Input/MobileInput.cs
  - Assets/Plugins/Thirdparty/Joystick Pack/Scripts/Base/Joystick.cs
documentation:
  - docs/project-architecture.md
priority: medium
type: Chore
ordinal: 7000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Сопоставь границы модулей с фактическими Unity-сборками до добавления asmdef. Явно определи направления ссылок, точки композиции Zenject и размещение инфраструктуры Unity, Addressables и ввода. В 490bd95 Joystick находится в Assets/Plugins без asmdef, поэтому MobileInput и CommonLevelInstaller зависят от типа в предварительной сборке Unity. Проверь доступность этой зависимости из целевых сборок и выбери место адаптера или другую совместимую границу. Сохрани GUID и пары ассетов с .meta.

## Проверка

Сверь граф ссылок и итоговые сборки после импорта в Unity, сверяй инспектор и GUID сериализованных компонентов. В Play Mode запусти StartScene и проверь меню, вход в уровень, джойстик и загрузку Addressables.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Граф зависимостей сборок ацикличен. После импорта Unity компилирует все затронутые сборки без ошибок видимости типов и отсутствующих ссылок.
- [ ] #2 Места сборки композиции и адаптера ввода явны. Bindings Zenject разрешаются, а джойстик передаёт ввод в штатном сценарии.
- [ ] #3 В затронутых сценах и префабах нет Missing Script, прежние ссылки по GUID и ключам Addressables разрешаются. Отключённый Defend компилируется и остаётся вне штатного пути запуска.
<!-- AC:END -->
