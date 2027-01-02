---
id: SURV-4
title: Привязать таймер, паузу и ресурсы к попытке
status: Review
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T11:08:00Z'
labels: []
dependencies:
  - SURV-3
  - SURV-10
references:
  - Assets/Scripts/Logic/Services/Level/LevelTimer.cs
  - Assets/Scripts/Logic/Services/Level/PauseService.cs
  - Assets/Scripts/Logic/Services/SceneLoader.cs
  - Assets/Scripts/Logic/Services/Level/LevelPrefabCache.cs
  - Assets/Scripts/Editor/SurvivalBattlePlayModeTests.cs
  - Assets/Scripts/UI/View/LevelTimerView.cs
  - Assets/Scripts/Editor/SurvivalScenePlayModeTests.cs
  - Assets/Scripts/Editor/SurvivalDeferredActionTests.cs
  - Assets/Scripts/Editor/LevelTimerTests.cs
documentation:
  - docs/project-architecture.md
priority: high
type: Chore
ordinal: 4000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Определи время жизни таймера, подписок и задач уровня. Согласуй обработку паузы и завершения и привяжи освобождение ресурсов к владельцам попытки и проекта. Проследи загрузку сцен, ассетов и экземпляров через Addressables, включая выход до завершения загрузки. Сохрани длительность уровня и игровые параметры базового сценария.

## Решение до реализации

С открытием Settings таймер останавливается до явного Resume. После Resume отсчёт идёт с сохранённого остатка. Время паузы не приближает победу. Если исход уже определён или игрок уходит в меню, закрытие окна не возобновляет бой.

## Проверка

В Play Mode дважды поставь бой на паузу, возобнови и вернись в меню, в том числе при выполняющейся загрузке. Сравни показания таймера и состояние ресурсов на одинаковых точках входа и выхода.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 На каждой попытке один таймер с базовой длительностью. Два цикла Settings → Resume соблюдают согласованное правило отсчёта и не размножают обработчики.
- [x] #2 После завершения, выхода из уровня и повторного входа таймеры, подписки и асинхронные операции прежней попытки не меняют состояние новой.
- [x] #3 Каждый дескриптор уровня освобождается своим владельцем, в том числе при отмене или выходе до окончания загрузки. После двух возвратов в меню количество таких дескрипторов возвращается к исходному для меню.
<!-- AC:END -->
