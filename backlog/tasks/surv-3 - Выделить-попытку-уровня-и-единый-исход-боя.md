---
id: SURV-3
title: Выделить попытку уровня и единый исход боя
status: Review
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-01T16:42:00Z'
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
documentation:
  - docs/project-architecture.md
priority: high
type: Chore
ordinal: 3000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Выдели границы Levels и Battle. Дай каждой попытке Survival владельца параметров, фазы и итогового состояния. Направь сигналы смерти героя и истечения таймера в единый переход, к которому привязано окно результата. Сохрани штатный маршрут из меню.

## Правило исхода

Если в кадре истечения времени герой погиб, засчитывается поражение при любом порядке сигналов. Для победы герой должен остаться жив к концу этого кадра. Зафиксируй правило в архитектурном документе.

## Проверка

Проверь смерть, истечение таймера и управляемую доставку обоих сигналов в одном кадре в обоих порядках. Пройди выход в меню из результата и повторный вход в Play Mode.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Каждая попытка запускается с собственными параметрами и имеет ровно один окончательный исход.
- [x] #2 Смерть и истечение таймера по отдельности дают ожидаемые результаты, а совпадение сигналов даёт один исход по согласованному правилу и открывает одно окно.
- [x] #3 Повторный или запоздалый сигнал завершённой попытки не изменяет её исход, не открывает новое окно и не влияет на следующую попытку.
<!-- AC:END -->
