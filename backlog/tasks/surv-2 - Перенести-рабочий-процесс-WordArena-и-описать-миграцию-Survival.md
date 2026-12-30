---
id: SURV-2
title: Перенести рабочий процесс WordArena и описать миграцию Survival
status: Review
assignee: []
created_date: '2026-12-30T16:05:00Z'
updated_date: '2026-12-30T19:48:00Z'
labels: []
dependencies: []
references:
  - .codex/validate_agent_system.py
  - https://github.com/IKaRus8/Survival/pull/9
documentation:
  - backlog/README.md
  - docs/project-architecture.md
  - .codex/agent-system/WORKFLOW.md
priority: high
type: Chore
ordinal: 2000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Адаптируй правила оркестрации, независимого ревью, PR и закрытия задач WordArena для Survival. Подключи Backlog.md и опиши текущую и целевую архитектуру в `docs/project-architecture.md` по данным базы `origin/develop` на 4a395a7 после перехода на Unity 6000.7.1f1. Вынеси будущую работу в отдельные карточки с зависимостями. Объём текущей задачи охватывает инструкции, их проверки, документацию и подготовку дорожной карты. Доставка согласована через PR в `develop`.

## Проверка

Проверь открытие и фильтрацию карточек в Backlog.md CLI, проверку агентной системы и правила закрытия на положительных и отрицательных примерах. Сверь исходное поведение с кодом, сценами и Addressables на целевой базе.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Инструкции задают выбор модели по сложности, маршруты ролей, независимое ревью правок кода и связь PLAN с PR.
- [x] #2 Backlog.md читает карточки SURV-1–SURV-9, зависимости разрешаются и не образуют циклов, статусы и правила закрытия задокументированы.
- [x] #3 Архитектурный документ отличает действующие связи сцен, Zenject и Addressables от будущих контрактов. Вопросы о приоритете смерти и истечения таймера и поведении таймера на паузе открыты.
- [x] #4 Изменения процесса и документации готовы к ревью в PR с целевой веткой develop. В составе PR только согласованный объём.
<!-- AC:END -->
