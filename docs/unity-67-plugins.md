# UNITY-67 · Аудит плагинов Survival

## Исходный граф

На срезе `490bd95` с Unity `6000.0.37f1` подключён 51 прямой пакет UPM, включая встроенные модули. В lock-файле 75 записей с учётом транзитивных пакетов. В `Assets` лежат 26 управляемых DLL. Для вывода о составе и размере Player нужна сборка целевой платформы с учётом настроек импорта DLL, линковки, сцен, Resources и Addressables.

## Итоговая поставка Unity 6000.7.1f1

Версия Editor закреплена в [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt). В ревизии `14861bb` после перехода на Unity `6000.7.1f1` было 44 прямых пакета и 60 записей в файле блокировки. Из графа удалён несовместимый `com.unity.modules.vr`, встроенный модуль `com.unity.modules.xr` сохранён.

На срезе `7a52a004` от 30 декабря 2026 года манифест содержал 41 прямой пакет UPM. В файле блокировки было 56 записей, включая транзитивные пакеты. В `Assets` было 15 управляемых DLL. [Ревизия Survival](https://github.com/IKaRus8/Survival/tree/7a52a0043a5371fd1dfd6f146232742d02076d53)

После подключения IkarGamesCore `v2.0.0` манифест содержит 42 прямых пакета, а файл блокировки — 59 записей. В граф вошли прямой пакет `com.ikargames.core` и две транзитивные зависимости `com.neuecc.unirx` и `com.unity.nuget.newtonsoft-json`. [Манифест](../Packages/manifest.json) · [Файл блокировки](../Packages/packages-lock.json)

### Сетевые зависимости и локальный Defend

Поставка исключает шесть прямых пакетов — Netcode for GameObjects (`com.unity.netcode.gameobjects`), Multiplayer Center (`com.unity.multiplayer.center`), Multiplayer Center Quickstart (`com.unity.multiplayer.center.quickstart`), Multiplayer Play Mode (`com.unity.multiplayer.playmode`), Multiplayer Tools (`com.unity.multiplayer.tools`) и Multiplayer Services (`com.unity.services.multiplayer`). В итоговом графе также отсутствуют Unity Transport и транзитивные сервисы этого набора — Authentication, Services Core, Deployment, Deployment API, QoS и Wire.

Из сцены Defend и префаба героя Defend сняты шесть сетевых компонентов, по три в каждом ассете. GUID сцены и префаба сохранены. Defend остаётся локальной сценой с отключённым входом из меню. `Hero` переведён на `MonoBehaviour`. После инициализации `Id` берётся из модели, до неё действует значение `hero_simple`. Zenject через `IInitializable` запускает держатель героя Defend, который реализует `IHeroHolder` через `IDefendHeroesHolder` и один раз запрашивает `hero_defend`. Спавнер загружает префаб через Addressables и создаёт героя в контейнере сцены. [DefendLevelScene](../Assets/Scenes/DefendLevelScene.unity) · [Держатель героя](../Assets/Scripts/Logic/Services/Level/Defend/DefendLevelHeroHolder.cs) · [Локальный спавнер](../Assets/Scripts/Logic/Services/Level/Defend/Hero/DefendLevelHeroSpawner.cs) · [Группа DefendSceneObjects](../Assets/AddressableAssetsData/AssetGroups/DefendSceneObjects.asset)

Окно Multiplayer Center входит в Editor Unity 6.7. Штатный сценарий Play Mode сохранён. Editor читает его как встроенный `Unity.Multiplayer.PlayMode.Editor.OrchestratedScenario`, начальной сценой остаётся `StartScene`. [Сценарий Play Mode](../Assets/Settings/PlayMode/StartScene.asset)

Все 13 проверенных ссылок на игровые спрайты после миграции разрешились по `fileID`. Результаты миграции ассетов зафиксированы в локальном журнале `Logs/UNITY-67-asset-migration.log`.

### Замена Odin Inspector

Папка `Assets/Plugins/Sirenix` и символы `ODIN_INSPECTOR*` удалены. Локальный `[RequiredReference]` заменил `[Required]` на 10 полях в семи скриптах. У полей сохранены имена, типы и `[SerializeField]`, поэтому существующие назначения ссылок сохраняются. Инспектор показывает сообщение, если ссылка пуста. Проверка действует в Editor и не блокирует импорт, сохранение или сборку базовых префабов, в которых ссылки назначаются в вариантах или экземплярах. [Атрибут](../Assets/Scripts/Utilities/RequiredReferenceAttribute.cs) · [Проверка в инспекторе](../Assets/Scripts/Editor/RequiredReferenceDrawer.cs)

Поля находятся в [Enemy](../Assets/Scripts/Logic/Unity/Enemy/Enemy.cs), [EnemyNav](../Assets/Scripts/Logic/Unity/Enemy/EnemyVariants/EnemyNav.cs), [EnemyViewController](../Assets/Scripts/Logic/Unity/Enemy/EnemyViewController.cs), [DefendObject](../Assets/Scripts/Logic/Unity/Player/DefendObject.cs), [Hero](../Assets/Scripts/Logic/Unity/Player/Hero.cs), [SettingsPopup](../Assets/Scripts/UI/Popups/SettingsPopup.cs) и [HpBarView](../Assets/Scripts/UI/View/HpBarView.cs).

### Удаление Entities, Timeline и Version Control

Из манифеста удалены Entities (`com.unity.entities`), Timeline (`com.unity.timeline`) и Version Control (`com.unity.collab-proxy`). Из файла блокировки также ушёл `com.unity.modules.hierarchy`, а `com.unity.modules.hierarchycore` остался. Файлы [EntitiesClientSettings](../ProjectSettings/EntitiesClientSettings.asset), [TimelineSettings](../ProjectSettings/TimelineSettings.asset) и [SceneTemplateSettings](../ProjectSettings/SceneTemplateSettings.json) сохранены.

### Замена Joystick Pack

Собственный [UI.Input.FloatingJoystick](../Assets/Scripts/UI/Input/FloatingJoystick.cs) показывает основание и ручку в точке нажатия в области ввода. Компонент захватывает один указатель и ограничивает длину вектора отклонения единицей. При отпускании захваченного указателя, отключении компонента, потере фокуса или приостановке приложения основание скрывается, ручка возвращается в центр, а направление сбрасывается. Джойстик также сбрасывается при отсоединении, удалении из Input System или отключении устройства, начавшего жест.

[Префаб джойстика](../Assets/Prefabs/UI/Floating%20Joystick.prefab) используется в [Survival](../Assets/Scenes/SurvivalLevelScene.unity) и [Defend](../Assets/Scenes/DefendLevelScene.unity). В обеих сценах `InputSystemUIInputModule` работает в режиме `AllPointersAsIs`. Указатели устройств обрабатываются независимо, поэтому джойстик сохраняет захват при движении другого устройства. [CommonLevelInstaller](../Assets/Scripts/Logic/Installers/CommonLevelInstaller.cs) привязывает `FloatingJoystick` из иерархии сцены через Zenject. [MobileInput](../Assets/Scripts/Logic/Services/Input/MobileInput.cs) каждый кадр переносит две оси в плоскость XZ с сохранением длины отклонения. [HeroMoveSystem](../Assets/Scripts/Logic/Services/Level/Hero/HeroMoveSystem.cs) получает это направление через `IInput` и передаёт его герою.

## Что оставить

- **DOTween.** [Hero](../Assets/Scripts/Logic/Unity/Player/Hero.cs) и [Enemy](../Assets/Scripts/Logic/Unity/Enemy/Enemy.cs) используют его для поворотов с прерыванием предыдущего поворота. [EnemyViewController](../Assets/Scripts/Logic/Unity/Enemy/EnemyViewController.cs) меняет цвет при попадании. [HealOrb](../Assets/Scripts/Logic/Unity/Orbs/HealOrb.cs) летит по дуге и ждёт завершения анимации перед уничтожением.
- **Input System, URP, uGUI, Addressables.** Они нужны для ввода, рендеринга, интерфейса и штатной загрузки сцен и ресурсов. [Группы Addressables](../Assets/AddressableAssetsData/AssetGroups)
- **Zenject, R3, UniTask.** Zenject связывает контексты сцен и проекта, R3 обслуживает подписки, UniTask используется для асинхронных операций. В проекте подключены UPM-пакет `com.cysharp.r3` и `R3.dll` из `Assets/Packages` с зависимостями из [Assets/packages.config](../Assets/packages.config). У Zenject отдельно оценить Signals, MemoryPoolMonitor и Reflection Baking в [OptionalExtras](../Assets/Plugins/Zenject/OptionalExtras). Режимы покрытия Reflection Baking указаны в [ProjectContext.prefab](../Assets/Resources/ProjectContext.prefab) и требуют проверки при чистке.
- **AI Navigation.** Локальная сцена Defend содержит компонент `NavMeshSurface` из пакета и использует сохранённый NavMesh. В префабе `Enemy_nav` есть компонент `NavMeshAgent` для движения по навигационной сетке. Пакет нужен для сохранения этой навигации в сцене, даже при отключённом входе из меню. [DefendLevelScene](../Assets/Scenes/DefendLevelScene.unity) · [Enemy_nav](../Assets/Prefabs/Level/Enemies/Enemy_nav.prefab)
- **NuGetForUnity пока оставить.** Обе DLL включены для Editor. Удаление возможно после проверки воспроизводимого восстановления существующих NuGet-зависимостей без этого инструмента в чистой копии. У A* Pathfinding Project найдены только осиротевшие [настройки](../ProjectSettings/com.arongranberg.astar/settings.asset). Кандидат на отдельную чистку настроек.

## Зависимости графических наборов

В локальном отчёте `Logs/PluginDependencies.txt` для `14861bb`, подготовленном в Unity `6000.7.1f1` для `StandaloneWindows64`, проверено 28 корней, из них 11 записей Addressables, 4 сцены и 13 ресурсов из Resources. Рекурсивный `AssetDatabase.GetDependencies` дал 112 уникальных путей в `Assets/Plugins`. Для таблицы сопоставлены уникальные пути из строк зависимостей с файлами наборов без папок и `.meta`. Файлы-источники из заголовков отчёта уже присутствуют среди зависимостей, поэтому их учёт не меняет число файлов.

| Набор | Найдено в отчёте | Файлов вне отчёта | Размер файлов вне отчёта на диске |
| --- | ---: | ---: | ---: |
| RPGMonsterBundlePolyart | 87 из 731 | 644 | ≈317,76 МиБ |
| Hovl Studio | 8 из 106 | 98 | ≈83,84 МиБ |
| Layer Lab | 10 из 933 | 923 | ≈33,55 МиБ |

Файлы вне отчёта образуют список для дальнейшей проверки. Перед решением об удалении проверить загрузку по ключам и строковым путям. Экономию в Player оценивать по сборке. Фильтр по `Demo` захватывает используемые спрайты Layer Lab. `Button01_Demo_Blue.png` есть в зависимостях GameEndedPopup, а `Button01_Demo_Green.png` — MenuScene и SettingsPopup. [GameEndedPopup](../Assets/Prefabs/UI/Popups/GameEndedPopup.prefab) · [MenuScene](../Assets/Scenes/MenuScene.unity) · [SettingsPopup](../Assets/Prefabs/UI/Popups/SettingsPopup.prefab)

## Результаты проверок

Миграция джойстика в Unity `6000.7.1f1` завершилась с кодом 0. Редактор подтвердил привязку префаба и ссылки на объекты джойстика в Survival и Defend. Локальный журнал `Logs/Unity67JoystickMigration.log`.

- **Windows x64.** Сборка Player и Addressables завершилась успешно. В сборке 9 бандлов. Среди управляемых сборок отсутствуют `Unity.Entities*`, `Unity.Timeline.dll` и сборки Collab. Встроенный `UnityEngine.TimelineFoundationModule.dll`, `DOTween.dll` и `DOTween.Modules.dll` присутствуют. Локальный журнал `Logs/Unity67-Stick-Windows.log`, строка 12377.
- **Play Mode.** В Unity `6000.7.1f1` с Addressables в режиме `Use Asset Database (fastest)` автоматизированный прогон `Run` прошёл 34 из 34 шагов с двумя входами в Survival через меню после запуска StartScene. `RunDefend` прошёл 27 из 27 шагов с двумя загрузками Defend и новым локальным героем при каждом входе. При отклонении джойстика на 0,45 подтверждено движение героя с соответствующей долей полной скорости. Локальные журналы `Logs/Unity67-Stick-Survival.log` и `Logs/Unity67-Stick-Defend.log`.
- **Указатели.** Виртуальные `Mouse` и `Touchscreen` прошли 24 из 24 шагов через штатный `InputSystemUIInputModule`. Движение мыши во время касания сохранило захват. `RemoveDevice` для управляющего указателя сбросил джойстик, после чего другое устройство смогло его захватить. Только на время этого прогона в batchmode ввод направлялся в Game View без фокуса. Локальный журнал `Logs/Unity67-Stick-Device2.log`, строка 1439.

Физический сенсор и мобильные сборки остаются за пределами этих автоматизированных проверок. Запуск Windows Player в batchmode проверялся на ревизии `14861bb`.

## Чек-лист повторной проверки

1. Проверить чистый импорт, компиляцию и ссылки в сценах и префабах на итоговом графе пакетов. В инспекторе убрать ссылку у поля с `[RequiredReference]` и вернуть её. Сообщение должно появиться и исчезнуть соответственно. На базовом префабе с пустой ссылкой убедиться, что предупреждение допускает сохранение и сборку, а в используемом варианте назначенная ссылка сохранилась.
2. Запустить [StartScene](../Assets/Scenes/StartScene.unity) → Menu → Play → Survival, проверить появление джойстика в точке нажатия, движение с малым и полным отклонением, захват одного указателя при втором касании и остановку после отпускания или отмены жеста. Во время захвата подвигать указатель другого устройства и отключить это устройство. Захват и направление сохраняются. Отсоединить управляющее устройство или отключить его через Input System. Джойстик скрывается, направление обнуляется, следующее нажатие начинает новый жест. Затем проверить выбор цели, повороты, стрельбу, попадание и мигание врага, полёт и подбор сферы лечения, паузу и повторный вход после выхода в меню. Отдельно открыть Defend в Editor и проверить, что при первом и повторном входе создаётся ровно один локальный `hero_defend`, сохранена ссылка на данные NavMesh, а вход из меню остаётся отключённым. Спавнер врагов в Defend отключён. [DefendLevelInstaller](../Assets/Scripts/Logic/Installers/DefendLevelInstaller.cs)
3. Собрать Addressables и Player для целевой платформы. Проверить запуск и загрузку контента в Player. Любой вывод об экономии подтвердить сравнением Build Report и состава Addressables при одинаковых настройках до и после.
