# Карта проекта Survival

## Требования и решения

[README](../../README.md) описывает учебный шутер с видом сверху, автоматическим выбором цели и стрельбой. Требования и критерии сверяй с поручением владельца и [активным планом](../../work/README.md).

[Оркестратор](../../AGENTS.md) отвечает за приёмку, принимает техническое решение с участием архитектора по [маршрутам](WORKFLOW.md#маршруты) и передаёт существенные развилки владельцу. Решения фиксируй в плане, выводы ревью и вопросы в [общих журналах](../../work/README.md#заметки-вопросы-и-кандидаты), принятые владельцем правила в инструкциях.

## База и совместная работа

- Используй [доску](../../backlog/README.md) для требований и зависимостей задач, [PLAN](../../work/README.md) для исполнения, [архитектуру](../../docs/project-architecture.md) для направлений миграции. [Аудит](../../docs/AUDIT.md) описывает исторический срез fd78af1, сверяй применимость по коду ветки.
- Рабочая база для разработки — `origin/develop`. Следуй [порядку Git](../../.agents/skills/survival-git/SKILL.md), проверь ветку, SHA и чужие изменения. До начала ознакомься с [preflight](WORKFLOW.md#подготовка-и-preflight).
- Карта сверена с кодом и ресурсами `develop` на `4a395a7` после миграции на Unity `6000.7.1f1`. Перед запуском сверь [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt) в текущей ревизии. По [правилам передачи](WORKFLOW.md#передача-работы-и-приёмка) оркестратор назначает одного владельца редактора и импорта на рабочую копию.

## Запуск и архитектура

В [манифесте](../../Packages/manifest.json) указаны Addressables, Input System, URP, uGUI, UniTask и R3. Игровой код использует [Zenject](../../Assets/Scripts/Logic/Installers/ProjectContextInstaller.cs), [R3](../../Assets/Scripts/Logic/Services/Input/MobileInput.cs) и [DOTween](../../Assets/Scripts/Logic/Unity/Player/Hero.cs). При миграции удалены сетевые пакеты, Entities, Timeline, Version Control, Odin Inspector и Joystick Pack. Состав зависимостей и результаты проверки импорта, сборки и игровых сценариев описаны в [отчёте миграции Unity](../../docs/unity-67-plugins.md).

1. В [списке сцен сборки](../../ProjectSettings/EditorBuildSettings.asset) включена только [StartScene](../../Assets/Scenes/StartScene.unity). [StartSceneInstaller](../../Assets/Scripts/Logic/Installers/StartSceneInstaller.cs) сразу создаёт [GameBootstrapper](../../Assets/Scripts/Logic/Services/GameBootstrapper.cs). Тот через [SceneLoader](../../Assets/Scripts/Logic/Services/SceneLoader.cs) загружает [MenuScene](../../Assets/Scenes/MenuScene.unity). Кнопка [play](../../Assets/Scripts/UI/Buttons/PlayButton.cs) вызывает [LevelLoader](../../Assets/Scripts/Logic/Services/Level/LevelLoader.cs), который сохраняет параметры попытки и через SceneLoader открывает [SurvivalLevelScene](../../Assets/Scenes/SurvivalLevelScene.unity).
2. Сверяй [ключи сцен и моделей](../../Assets/Scripts/Data.Interfaces/Constants/Constants.cs) с [MenuScene](../../Assets/AddressableAssetsData/AssetGroups/MenuScene.asset), [LevelObjects](../../Assets/AddressableAssetsData/AssetGroups/LevelObjects.asset) и другими [группами Addressables](../../Assets/AddressableAssetsData/AssetGroups). Для окон проверь [презентеры](../../Assets/Scripts/Logic/Presenters) и [LevelUI](../../Assets/AddressableAssetsData/AssetGroups/LevelUI.asset). Сопоставь GUID записи с `.meta` целевого ресурса.
3. [DefendLevelScene](../../Assets/Scenes/DefendLevelScene.unity) открывается отдельно в Editor. Кнопка `play defend` в меню отключена, адреса сцены в группах нет. При входе [DefendLevelHeroHolder](../../Assets/Scripts/Logic/Services/Level/Defend/DefendLevelHeroHolder.cs) один раз запрашивает локального героя `hero_defend` из [DefendSceneObjects](../../Assets/AddressableAssetsData/AssetGroups/DefendSceneObjects.asset).

| Область | Владелец и связи |
| --- | --- |
| Проект | [ProjectContext](../../Assets/Plugins/Zenject/Source/Install/Contexts/ProjectContext.cs) переживает смену сцен. [ProjectContextInstaller](../../Assets/Scripts/Logic/Installers/ProjectContextInstaller.cs) связывает загрузку сцен, ассетов, окна, [модели](../../Assets/Scripts/Data/GameEntities.cs) и [настройки появления врагов](../../Assets/Scripts/Data/GameSettings.cs). [AssetService](../../Assets/Scripts/Logic/Services/AssetService.cs) хранит дескрипторы Addressables до своего `Dispose`. |
| Уровень | [LevelSceneInstaller](../../Assets/Scripts/Logic/Installers/LevelSceneInstaller.cs) связывает героя, сетку, врагов и пул снарядов Survival. [CommonLevelInstaller](../../Assets/Scripts/Logic/Installers/CommonLevelInstaller.cs) добавляет ввод, бой, паузу и презентеры. При уничтожении контекста [MonoKernel](../../Assets/Plugins/Zenject/Source/Runtime/Kernels/MonoKernel.cs) вызывает освобождение зарегистрированных `IDisposable`. Проверяй снятие подписок R3 и остановку задач UniTask при выходе. |
| Ввод | [FloatingJoystick](../../Assets/Scripts/UI/Input/FloatingJoystick.cs) в каждой игровой сцене отслеживает один захваченный указатель. [MobileInput](../../Assets/Scripts/Logic/Services/Input/MobileInput.cs) переносит его направление в плоскость XZ с сохранением величины отклонения. [HeroMoveSystem](../../Assets/Scripts/Logic/Services/Level/Hero/HeroMoveSystem.cs) получает его через `IInput`. |
| Состояние боя | [HeroHolder](../../Assets/Scripts/Logic/Services/Level/Hero/HeroHolder.cs) публикует героя через `HeroRx`, [EnemyProvider](../../Assets/Scripts/Logic/Providers/Level/Enemies/EnemyProvider.cs) хранит врагов, [ProjectilesPool](../../Assets/Scripts/Logic/Services/Level/Pools/ProjectilesPool.cs) переиспользует снаряды. [DamageSystem](../../Assets/Scripts/Logic/Services/Level/Attack/DamageSystem.cs) передаёт урон цели через `IDamageable`. |
| Контракты | Сверяй реализацию и потребителей в парах [Data.Interfaces](../../Assets/Scripts/Data.Interfaces) и [Data](../../Assets/Scripts/Data), [Logic.Interfaces](../../Assets/Scripts/Logic.Interfaces) и [Logic](../../Assets/Scripts/Logic), [UI.Interfaces](../../Assets/Scripts/UI.Interfaces) и [UI](../../Assets/Scripts/UI). Кнопки вызывают интерфейсы логики, презентеры открывают окна через контракты UI. |

## Проверки

В [манифесте](../../Packages/manifest.json) подключён Unity Test Framework. Собственных тестов игры, команды сборки и CI в репозитории не найдено. Платформу и параметры сборки уточняй у владельца.

Открой StartScene в Unity и запусти Play Mode. Ниже приведены сценарии по коду и ресурсам.

| Действие | Что проверить |
| --- | --- |
| Дождись меню и нажми `play`. Подвигай экранный джойстик и подпусти врагов. | Один герой перемещается со скоростью, пропорциональной отклонению джойстика, и останавливается после отпускания. [Цель выбирается](../../Assets/Scripts/Logic/Services/Level/Hero/PlayerTargetObserver.cs) и [стрельба начинается](../../Assets/Scripts/Logic/Services/Level/Hero/HeroAttackService.cs) без отдельной команды. Удары врагов уменьшают здоровье героя. |
| В бою открой [Settings](../../Assets/Prefabs/UI/Popups/SettingsPopup.prefab), нажми `Resume`, повтори. | [Пауза](../../Assets/Scripts/Logic/Presenters/SettingsPopupPresenter.cs) останавливает новые циклы стрельбы и появления врагов. После закрытия они возобновляются без удвоения. [PauseService](../../Assets/Scripts/Logic/Services/Level/PauseService.cs) вызывает только обработчики `IPauseHandler`. |
| Выбери `Back to menu` в Settings, снова нажми `play` и дай врагам убить героя. | После [смерти героя](../../Assets/Scripts/Logic/Services/Level/Survival/Hero/SurvivalLevelHeroDeathObserver.cs) появляется одно окно [Game over](../../Assets/Prefabs/UI/Popups/GameEndedPopup.prefab). Нажми `Menu` и начни ещё раз. Проверь отсутствие старых объектов и повторных обработчиков. |

Проверь также запуск таймера на 120 секунд, исход по времени, смерть, подбор сферы лечения, повторный вход и освобождение прошлой попытки по [плану миграции](../../docs/project-architecture.md). Зафиксируй фактический результат для одновременных событий до принятия продуктового приоритета.

По [правилам проверки](WORKFLOW.md#проверки-и-ревью) укажи ревизию, местные изменения, версию Unity, режим Addressables, действия, результат, сообщения Console и пропуски. Ссылку на локальный отчёт или сами результаты внеси в план.

[Агентную систему](WORKFLOW.md#проверка-агентной-системы) проверяй из корня на Python 3.11+ с модулем [`tomllib`](../validate_agent_system.py) командой `python -B .codex/validate_agent_system.py`. Для активного плана добавь `--require-plan`. При правках проверяющих скриптов выполни `python -B .codex/test_agent_system.py`.

## Доставка

Порученная реализация карточки проходит через [ветку и PR](WORKFLOW.md#локальная-доставка-и-публикация) в develop. Сохраняй Review и PLAN до явного разрешения на merge. Для иного поручения проверь условия публикации отдельно. Ссылка на itch.io в README не даёт права публиковать сборку.
