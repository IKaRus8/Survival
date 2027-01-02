---
id: SURV-8
title: Перевести UI и презентеры на типизированные команды
status: Review
assignee: []
created_date: '2026-12-30T16:07:00Z'
updated_date: '2027-01-02T16:04:00Z'
labels: []
dependencies:
  - SURV-7
references:
  - Assets/Scripts/Logic/Presenters/SettingsPopupPresenter.cs
  - Assets/Scripts/Logic/Presenters/GameEndedPopupPresenter.cs
  - Assets/Scripts/UI/Popups/SettingsPopup.cs
  - Assets/Scripts/UI/Popups/GameEndedPopup.cs
  - Assets/AddressableAssetsData/AssetGroups/LevelUI.asset
documentation:
  - docs/project-architecture.md
priority: medium
type: Chore
ordinal: 8000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Выдели команды запуска, открытия настроек, возобновления и выхода в меню. Свяжи кнопки с командами, а отображение Settings, таймера и результата с контрактами попытки. Управляй подписками и открытыми окнами на границе их владельца. Сохрани существующие экраны и Addressables, интерфейс использует принятые сценарии результата и паузы.

## Проверка

В Play Mode проверь каждую команду через текущие кнопки. Повтори открытие Settings и Resume, выход в меню из настроек и из результата, затем сыграй новую попытку с каждым итогом.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Кнопки отправляют типизированные команды и не вызывают загрузку сцен или переход фазы напрямую. Переходы исполняются владельцем состояния.
- [x] #2 В двух циклах Settings → Resume показано по одному окну на открытие и получено по одному возобновлению. Выход в меню из открытых окон не возобновляет завершённую попытку.
- [x] #3 Вид таймера и окно результата отображают состояние текущей попытки, а прежние окна и подписки не участвуют в повторном входе.
- [x] #4 В существующем окне результата Survival виден заголовок Victory при победе и Defeat при поражении.
<!-- AC:END -->
