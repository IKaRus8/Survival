---
id: SURV-5
title: Разграничить Heroes, Enemies и Combat и проверить пул
status: Review
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T13:01:00Z'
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
documentation:
  - docs/project-architecture.md
priority: high
type: Chore
ordinal: 5000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Разграничь состояние и жизненный цикл героя, врагов и боя. Проведи выбор цели, атаки и урон через их контракты. Проверь регистрацию врагов, возврат снарядов в пул и полную инициализацию при повторной выдаче. Сохрани параметры и правила боя из SURV-1.

## Проверка

В Play Mode проверь движение героя, появление врагов, потерю текущей цели, попадание, промах, паузу и повторный вход. Принудительно выдай один и тот же экземпляр снаряда дважды и сверяй состояние перед каждым использованием.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Герой перемещается, автоматически выбирает цель и атакует, враг наносит урон герою. Смена либо гибель выбранной цели в бою не оставляет устаревшей ссылки или повторной атаки.
- [x] #2 Один зарегистрированный контакт снаряда наносит урон один раз. Попадание и истечение времени жизни возвращают снаряд в пул по одному разу.
- [x] #3 При повторной выдаче экземпляр использует параметры новой атаки и не сохраняет прежнюю цель, столкновение или время жизни.
- [x] #4 После паузы, смерти и выхода в меню обработчики боя и реестры попытки корректно освобождаются. Новый вход продолжает бой с чистыми реестрами.
<!-- AC:END -->
