---
id: SURV-9
title: Проверить миграцию Survival целиком
status: ToDo
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T08:45:00Z'
labels: []
dependencies:
  - SURV-8
references:
  - ProjectSettings/ProjectVersion.txt
  - ProjectSettings/EditorBuildSettings.asset
  - Assets/AddressableAssetsData/AssetGroups
  - docs/survival-baseline.md
  - Assets/Scripts/Editor
documentation:
  - docs/project-architecture.md
priority: medium
type: Chore
ordinal: 9000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Пройди штатный маршрут из StartScene на итоговой ревизии и сравни результаты с SURV-1. Проверь границы модулей, привязки Zenject и Addressables, жизненный цикл попытки и совместимость сериализации. Для принятых изменений сценариев укажи решение владельца. Разбери подтверждённые расхождения по правилам проекта до приёмки.

## Проверка

В версии Unity из ProjectSettings/ProjectVersion.txt (на 4a395a7 это 6000.7.1f1) прогони Play Mode с режимом Addressables из базовой проверки и выполни сборку для согласованной платформы. По каждому результату отдельно укажи Play Mode, компиляцию или чтение кода.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Отчёт указывает итоговый SHA, версию Unity, режим Addressables, выполненные проверки и платформу сборки. Все сценарии SURV-1 пройдены или их итог изменён по зафиксированному решению владельца.
- [ ] #2 Проверены оба исхода боя, конфликт исходов по принятому приоритету, пауза, пул, сферы, выход в меню и две повторные попытки через штатный маршрут.
- [ ] #3 Компиляция и сборка на согласованной платформе проходят. Нет новых ошибок в Console, Missing Script, разорванных ключей Addressables и наблюдаемых ресурсов прежней попытки.
- [ ] #4 Документ архитектуры соответствует итоговым владельцам, контрактам и графу сборок. Остаточные подтверждённые находки оформлены по правилам рабочих файлов.
- [ ] #5 После переноса на IkarGamesCore проверены две выгрузки с возвратом числа дескрипторов к исходному, выход при загрузке окна и префаба, жест джойстика при открытии Settings, однократная доставка событий и выдача снаряда в Defend.
<!-- AC:END -->
