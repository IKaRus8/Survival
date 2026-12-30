# UNITY-67 · Аудит плагинов Survival

## Исходный граф

На срезе `490bd95` подключён 51 прямой пакет UPM, включая встроенные модули. В lock-файле 75 записей с учётом транзитивных пакетов. В `Assets` лежат 26 управляемых DLL. Для вывода о составе и размере Player нужна сборка целевой платформы с учётом настроек импорта DLL, линковки, сцен, Resources и Addressables.

## Итоговая поставка Unity 6000.7.1f1

В итоговом манифесте 44 прямых пакета UPM, в lock-файле 60 записей с учётом транзитивных пакетов, в `Assets` 15 управляемых DLL. Из графа удалён несовместимый `com.unity.modules.vr`. Встроенный модуль `com.unity.modules.xr` сохранён. [Манифест](../Packages/manifest.json) · [Lock-файл](../Packages/packages-lock.json)

### Сетевые зависимости и локальный Defend

Поставка исключает шесть прямых пакетов — Netcode for GameObjects (`com.unity.netcode.gameobjects`), Multiplayer Center (`com.unity.multiplayer.center`), Multiplayer Center Quickstart (`com.unity.multiplayer.center.quickstart`), Multiplayer Play Mode (`com.unity.multiplayer.playmode`), Multiplayer Tools (`com.unity.multiplayer.tools`) и Multiplayer Services (`com.unity.services.multiplayer`). В итоговом графе также отсутствуют Unity Transport и транзитивные сервисы этого набора — Authentication, Services Core, Deployment, Deployment API, QoS и Wire.

Из сцены Defend и префаба героя Defend сняты шесть сетевых компонентов, по три в каждом ассете. GUID сцены и префаба сохранены. Defend остаётся локальной сценой с отключённым входом из меню. `Hero` переведён на `MonoBehaviour`. После инициализации `Id` берётся из модели, до неё действует значение `hero_simple`. Zenject через `IInitializable` запускает держатель героя Defend, который реализует `IHeroHolder` через `IDefendHeroesHolder` и один раз запрашивает `hero_defend`. Спавнер загружает префаб через Addressables и создаёт героя в контейнере сцены. [DefendLevelScene](../Assets/Scenes/DefendLevelScene.unity) · [Держатель героя](../Assets/Scripts/Logic/Services/Level/Defend/DefendLevelHeroHolder.cs) · [Локальный спавнер](../Assets/Scripts/Logic/Services/Level/Defend/Hero/DefendLevelHeroSpawner.cs) · [Группа DefendSceneObjects](../Assets/AddressableAssetsData/AssetGroups/DefendSceneObjects.asset)

Окно Multiplayer Center входит в Editor Unity 6.7. Штатный сценарий Play Mode сохранён. Editor читает его как встроенный `Unity.Multiplayer.PlayMode.Editor.OrchestratedScenario`, начальной сценой остаётся `StartScene`. [Сценарий Play Mode](../Assets/Settings/PlayMode/StartScene.asset)

Все 13 проверенных ссылок на игровые спрайты после миграции разрешились по `fileID`. Результаты миграции ассетов зафиксированы в локальном журнале `Logs/UNITY-67-asset-migration.log`.

### Замена Odin Inspector

Папка `Assets/Plugins/Sirenix` и символы `ODIN_INSPECTOR*` удалены. Локальный `[RequiredReference]` заменил `[Required]` на 10 полях в семи скриптах. У полей сохранены имена, типы и `[SerializeField]`, поэтому существующие назначения ссылок сохраняются. Инспектор показывает сообщение, если ссылка пуста. Проверка действует в Editor и не блокирует импорт, сохранение или сборку базовых префабов, в которых ссылки назначаются в вариантах или экземплярах. [Атрибут](../Assets/Scripts/Utilities/RequiredReferenceAttribute.cs) · [Проверка в инспекторе](../Assets/Scripts/Editor/RequiredReferenceDrawer.cs)

Поля находятся в [Enemy](../Assets/Scripts/Logic/Unity/Enemy/Enemy.cs), [EnemyNav](../Assets/Scripts/Logic/Unity/Enemy/EnemyVariants/EnemyNav.cs), [EnemyViewController](../Assets/Scripts/Logic/Unity/Enemy/EnemyViewController.cs), [DefendObject](../Assets/Scripts/Logic/Unity/Player/DefendObject.cs), [Hero](../Assets/Scripts/Logic/Unity/Player/Hero.cs), [SettingsPopup](../Assets/Scripts/UI/Popups/SettingsPopup.cs) и [HpBarView](../Assets/Scripts/UI/View/HpBarView.cs).

## Три пакета для отдельной оценки

| Пакеты | Условие удаления |
| --- | --- |
| Entities (`com.unity.entities`), Timeline (`com.unity.timeline`) | В игровом коде и ресурсах не выявлено использования. Проверить разрешение зависимостей и редакторские сценарии. |
| Version Control (`com.unity.collab-proxy`) | Кандидат при работе команды через Git без Unity Version Control. |

При отдельной чистке сохранить [EntitiesClientSettings](../ProjectSettings/EntitiesClientSettings.asset), [TimelineSettings](../ProjectSettings/TimelineSettings.asset) и [SceneTemplateSettings](../ProjectSettings/SceneTemplateSettings.json). Проверить, что используемые окна и сценарии по-прежнему читают эти данные.

## Что стоит заменить своим кодом

| Плагин | Минимальная замена |
| --- | --- |
| DOTween | Отдельный шаг. [Hero](../Assets/Scripts/Logic/Unity/Player/Hero.cs) и [Enemy](../Assets/Scripts/Logic/Unity/Enemy/Enemy.cs) поворачиваются с прерыванием предыдущего поворота, [EnemyViewController](../Assets/Scripts/Logic/Unity/Enemy/EnemyViewController.cs) меняет цвет, [HealOrb](../Assets/Scripts/Logic/Unity/Orbs/HealOrb.cs) летит по дуге и ожидает завершения полёта перед уничтожением. Перенести эти операции с сохранением времени, прерывания, возврата цвета и обработки уничтожения объекта. |
| Joystick Pack | Отдельный шаг. [Floating Joystick](../Assets/Prefabs/UI/Floating%20Joystick.prefab) используется в сценах Survival и Defend. [CommonLevelInstaller](../Assets/Scripts/Logic/Installers/CommonLevelInstaller.cs) привязывает `Joystick` из иерархии через Zenject, а [MobileInput](../Assets/Scripts/Logic/Services/Input/MobileInput.cs) читает оси. Собственный экранный компонент должен сохранять появление ручки по касанию, сброс при отпускании, направление движения и подключение к существующему вводу. |

## Что оставить

- **Input System, URP, uGUI, Addressables.** Они нужны для ввода, рендеринга, интерфейса и штатной загрузки сцен и ресурсов. [Группы Addressables](../Assets/AddressableAssetsData/AssetGroups)
- **Zenject, R3, UniTask.** Zenject связывает контексты сцен и проекта, R3 обслуживает подписки, UniTask используется для асинхронных операций. В проекте подключены UPM-пакет `com.cysharp.r3` и `R3.dll` из `Assets/Packages` с зависимостями из [Assets/packages.config](../Assets/packages.config). У Zenject отдельно оценить Signals, MemoryPoolMonitor и Reflection Baking в [OptionalExtras](../Assets/Plugins/Zenject/OptionalExtras). Режимы покрытия Reflection Baking указаны в [ProjectContext.prefab](../Assets/Resources/ProjectContext.prefab) и требуют проверки при чистке.
- **AI Navigation.** Локальная сцена Defend содержит компонент `NavMeshSurface` из пакета и использует сохранённый NavMesh. В префабе `Enemy_nav` есть компонент `NavMeshAgent` для движения по навигационной сетке. Пакет нужен для сохранения этой навигации в сцене, даже при отключённом входе из меню. [DefendLevelScene](../Assets/Scenes/DefendLevelScene.unity) · [Enemy_nav](../Assets/Prefabs/Level/Enemies/Enemy_nav.prefab)
- **NuGetForUnity пока оставить.** Обе DLL включены для Editor. Удаление возможно после проверки воспроизводимого восстановления существующих NuGet-зависимостей без этого инструмента в чистой копии. У A* Pathfinding Project найдены только осиротевшие [настройки](../ProjectSettings/com.arongranberg.astar/settings.asset). Кандидат на отдельную чистку настроек.

## Зависимости графических наборов

В локальном отчёте `Logs/PluginDependencies.txt` Unity `6000.7.1f1` для `StandaloneWindows64` проверено 28 корней, из них 11 записей Addressables, 4 сцены и 13 ресурсов из Resources. Рекурсивный `AssetDatabase.GetDependencies` дал 112 уникальных путей в `Assets/Plugins`. Для таблицы сопоставлены уникальные пути из строк зависимостей с файлами наборов без папок и `.meta`. Файлы-источники из заголовков отчёта уже присутствуют среди зависимостей, поэтому их учёт не меняет число файлов.

| Набор | Найдено в отчёте | Файлов вне отчёта | Размер файлов вне отчёта на диске |
| --- | ---: | ---: | ---: |
| RPGMonsterBundlePolyart | 87 из 731 | 644 | ≈317,76 МиБ |
| Hovl Studio | 8 из 106 | 98 | ≈83,84 МиБ |
| Layer Lab | 10 из 933 | 923 | ≈33,55 МиБ |

Файлы вне отчёта образуют список для дальнейшей проверки. Перед решением об удалении проверить загрузку по ключам и строковым путям. Экономию в Player оценивать по сборке. Фильтр по `Demo` захватывает используемые спрайты Layer Lab. `Button01_Demo_Blue.png` есть в зависимостях GameEndedPopup, а `Button01_Demo_Green.png` — MenuScene и SettingsPopup. [GameEndedPopup](../Assets/Prefabs/UI/Popups/GameEndedPopup.prefab) · [MenuScene](../Assets/Scenes/MenuScene.unity) · [SettingsPopup](../Assets/Prefabs/UI/Popups/SettingsPopup.prefab)

## Проверки для приёмки

1. Проверить чистый импорт, компиляцию и ссылки в сценах и префабах на итоговом графе пакетов. В инспекторе убрать ссылку у поля с `[RequiredReference]` и вернуть её. Сообщение должно появиться и исчезнуть соответственно. На базовом префабе с пустой ссылкой убедиться, что предупреждение допускает сохранение и сборку, а в используемом варианте назначенная ссылка сохранилась.
2. Запустить [StartScene](../Assets/Scenes/StartScene.unity) → Menu → Play → Survival, проверить джойстик, выбор цели, повороты, стрельбу, попадание и мигание врага, полёт и подбор сферы лечения, паузу и повторный вход после выхода в меню. Отдельно открыть Defend в Editor и проверить, что при первом и повторном входе создаётся ровно один локальный `hero_defend`, сохранена ссылка на данные NavMesh, а вход из меню остаётся отключённым. Спавнер врагов в Defend отключён. [DefendLevelInstaller](../Assets/Scripts/Logic/Installers/DefendLevelInstaller.cs)
3. Собрать Addressables и Player для целевой платформы. Проверить запуск и загрузку контента в Player. Любой вывод об экономии подтвердить сравнением Build Report и состава Addressables при одинаковых настройках до и после.
