---
id: SURV-1
title: Зафиксировать запуск и регрессионные сценарии Survival
status: Review
assignee: []
created_date: '2026-12-30T16:05:00Z'
updated_date: '2027-01-01T15:31:00Z'
labels: []
dependencies: []
references:
  - ProjectSettings/EditorBuildSettings.asset
  - Assets/Scenes/StartScene.unity
  - Assets/Scripts/Logic/Installers/LevelSceneInstaller.cs
documentation:
  - .codex/agent-system/PROJECT.md
  - docs/project-architecture.md
  - docs/survival-baseline.md
priority: high
type: Chore
ordinal: 1000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Подготовь воспроизводимую точку отсчёта для миграции. Начни с `StartScene` в настройках сборки и пройди штатный путь через меню в Survival. Зафиксируй наблюдаемое поведение таймера, паузы, завершения, повторного входа и подбора сфер. Известные расхождения сохрани с шагами воспроизведения и привяжи к этапам миграции.

## Проверка

В Unity Play Mode проведи старт из `StartScene` и проверочные прогоны с выходом в меню. Тот же список используй для приёмки каждого этапа и итоговой сверки.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Отчёт указывает SHA, версию Unity и режим Addressables. Для каждого сценария есть условия, действия, наблюдение и сообщения Console.
- [x] #2 Зафиксированы заход из StartScene, ввод джойстиком, автоатака, урон герою и подбор сферы лечения с описанием подготовки условий.
- [x] #3 Проверены смерть героя, истечение таймера, два цикла Settings → Resume и два выхода в меню с повторным входом. Записаны число окон, показания таймера и признаки работы старых задач после выхода.
- [x] #4 По Unity, компиляции и чтению кода приведены отдельные результаты. Маршрут активного Survival описан отдельно от отключённого Defend.
<!-- AC:END -->
