# Survival · Аудит кода и истории Git

**Срез `develop` на `fd78af1c181df0fb3181a66240c6e69f3b40f91c`.** В первую очередь стоит защитить бой от изменения состояния во время ожидания и ограничить рост двух коллекций. Потеря цели способна остановить автострельбу, смертельный удар не прерывает замах врага, а промахи и перемещение героя увеличивают объём покадровой работы.

Проверены авторские скрипты, настройки и основные связи сцен с префабами. Сценарии ниже получены чтением кода и сериализованных данных. Для сетки выполнен отдельный расчёт. Игровые сценарии в Unity ещё предстоит воспроизвести. Сторонние плагины целиком не ревизировались. [Карта проекта](../.codex/agent-system/PROJECT.md) содержит точки запуска и порядок проверки. [Журнал кандидатов](../work/TASK-CANDIDATES.md) связывает находки с очередью работ.

| Очередь | Проблемы | Ожидаемый результат исправления |
| --- | --- | --- |
| Высокая | A01–A02, прерванные атаки | Герой продолжает стрелять после смены цели, мёртвый враг не бьёт |
| Высокая | A03–A04, пул и сетка | Число активных пуль и размер сетки ограничены длительностью жизни и размером поля |
| Средняя | A05–A08, пауза, темп боя, попадания и загрузка | Повторные действия и границы кадра не нарушают состояние игры |
| Средняя | A09–A11, длительная сессия и ошибки загрузки | После нескольких забегов нет накопления дескрипторов, доступен повтор, рядом появляются враги |
| Низкая | A12, устаревший компонент | Сцена меню открывается без потерянного скрипта |

## Применимость к ветке PR

Этот отчёт сохраняет наблюдения на `fd78af1`. На базе `4a395a7` с Unity `6000.7.1f1` сценарий A01 закрыт проверкой сброса и замены цели после ожидания, а GUID из A12 удалён из `MenuScene`. В A10 переход теперь проходит через `LevelLoader`, кнопка по-прежнему выключается до загрузки. Изменились здоровье героя, таймер и сферы. Остальные находки сверяйте по коду рабочей ветки перед переносом в карточки. Номера строк в исторических разделах относятся к исходному снимку. [HeroAttackService](../Assets/Scripts/Logic/Services/Level/Hero/HeroAttackService.cs) · [Текущая архитектура](project-architecture.md)

В `4a395a7` сетевой спавнер удалён. Локальная сцена Defend создаёт `hero_defend` через сценический держатель с обоими контрактами героя. Вход из меню остаётся отключённым, адрес сцены отсутствует. Замечания ниже о сетевой инициализации и прежних привязках относятся к исторической реализации Defend. [Миграция Unity 6.7](unity-67-plugins.md#сетевые-зависимости-и-локальный-defend)

В SURV-5 для A01–A03 действуют сценический `ICombat`, проверка активации врага после ожидания и завершение выдачи снаряда при контакте или истечении 3 с. К A05 относится сохранённый полёт уже выпущенного снаряда под Settings. Актуальные условия и сценарии проверки приведены в архитектуре. [ICombat](../Assets/Scripts/Features/Combat/Interfaces/ICombat.cs) · [Проверки SURV-5](project-architecture.md#проверки-surv-5)

## Что показал Git

- В локальной истории `develop` 36 коммитов. `main` указывает на `679ef01` от 02.10.2024 с сообщением `v 0.1.0 (#8)`. Последний коммит `develop` от 24.01.2025 обновляет README. Последняя правка скриптов в `c185e52` от 20.01.2025 затрагивает Defend.
- Общий предок веток — `4885dab`. Подсчёт уникальных коммитов даёт 1 слева и 34 справа, но дерево `679ef01` совпадает с деревом `5457f7d` на линии `develop` вплоть до идентификатора `c4cdf8920e071d2a0e4d7b0ad522cfa3cc56d05d`. Реальные отличия от выпущенного снимка удобно изучать по **26 последующим коммитам**. Для проверки содержимого используй две конечные точки, сравнение через общий предок захватит и ранний код.
- Между снимками добавлялись сетка, снаряды, UI настроек и прототип Defend. При подсчёте без обнаружения переименований изменения затрагивают 194 пути C# в `Assets/Scripts`, включая переносы. В начале проверки локальные ветки совпадали с локальными ссылками `origin/main` и `origin/develop`. Данные сервера не запрашивались.
- Исходный рабочий каталог уже отличался от HEAD. Unity изменена с `6000.0.33f1` на `6000.0.37f1`, Input System с `1.11.2` на `1.12.0`, Burst в lock-файле с `1.8.18` на `1.8.19`. Отсутствуют `Assets/AddressableAssetsData/link.xml` и его `.meta`, есть новые файлы Sirenix. Git также показывал DOTween и несколько настроек редактора с предупреждениями о концах строк. Скрипты, сцены, префабы и группы Addressables совпали с HEAD. Перед выпуском стоит отдельно воспроизвести сборку Addressables и Player на выбранной версии, проверить результат stripping и только затем решать судьбу `link.xml`.

```powershell
git status -sb
git rev-list --left-right --count 679ef01...fd78af1
git show -s --format="%h %T" 679ef01 5457f7d
git log --oneline 5457f7d..fd78af1
git diff --no-renames --shortstat 679ef01 fd78af1 -- "Assets/Scripts/*.cs"
```

## Штатный сценарий Survival

[StartScene](../ProjectSettings/EditorBuildSettings.asset#L9) запускает [GameBootstrapper](../Assets/Scripts/Logic/Services/GameBootstrapper.cs#L14). [SceneLoader](../Assets/Scripts/Logic/Services/SceneLoader.cs#L10) загружает меню и затем уровень через Addressables. [LevelSceneInstaller](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Installers/LevelSceneInstaller.cs#L37) и [CommonLevelInstaller](../Assets/Scripts/Logic/Installers/CommonLevelInstaller.cs#L36) регистрируют игровые сервисы. [Модели](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Data/GameEntities.cs#L25) задают герою 500 HP, скорость 4 и урон 30, простому врагу 50 HP, базовую скорость 1,5 и урон 10. Это исходные условия для проверок ниже.

### A01. Сброс цели завершает цикл автострельбы

[HeroAttackService](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Hero/HeroAttackService.cs#L70) проверяет цель перед [подготовкой на 200 мс](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Unity/Player/Hero.cs#L96), затем на строке 92 заново читает `_targetRx.Value.Position`. [PlayerTargetObserver](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Hero/PlayerTargetObserver.cs#L47) каждые 300 мс пересчитывает цель. Когда живой противник выходит за радиус и замены нет, на строке 90 записывается `null`. Исключение завершает `AttackProcess`. При появлении следующей цели этот цикл самостоятельно не запускается.

**Проверка.** Оставить одного противника и отступить при подготовке второго выстрела. Для детерминированной проверки сбросить цель на 100-й мс подготовки, затем назначить живую. После ожидания проверить отмену, текущего героя и пригодность цели. При потере цели продолжить цикл без выстрела. Новая цель должна обстреливаться без открытия настроек.

### A02. Смерть не прерывает подготовленный удар

[EnemyStatesObserver](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Enemy/EnemyStatesObserver.cs#L94) после `await enemy.AttackPrepare()` безусловно передаёт урон в [DamageSystem](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Attack/DamageSystem.cs#L50). [Enemy.AttackPrepare](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Unity/Enemy/Enemy.cs#L86) ждёт 400 мс без токена. При смерти [CancelAttack](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Unity/Enemy/Enemy.cs#L128) отменяет ожидание в другом объекте, отвечающем за интервал после удара. Захваченная цель всё ещё доступна.

**Проверка.** Добить врага на 200-й мс замаха и проверить HP героя через 500 мс. Контрольный живой враг в контакте должен снять ровно 10 HP. Отменять замах при смерти, выгрузке и паузе, перед уроном проверять участников. Проверить тот же объект после возврата в бой, чтобы старая операция не повлияла на новую жизнь.

### A03. Промахнувшиеся пули остаются активными

[RangeAttackModel](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Data/Models/Attack/RangeAttackModel.cs#L20) задаёт 3 секунды. [Projectile](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Unity/Projectiles/Projectile.cs#L37) сохраняет лимит, но `Update` только перемещает пулю. Единственный вызов [RemoveProjectile](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Projectiles/ProjectilesCollisionSystem.cs#L44) выполняется при попадании. [Провайдер](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Providers/Level/Projectiles/ProjectilesProvider.cs#L29) на каждом кадре снова выбирает все промахи для поиска столкновений. У [пула](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Installers/LevelSceneInstaller.cs#L53) начальный размер 10.

**Проверка.** Выпустить серию пуль по пустой траектории и через 3 секунды игрового времени после последней проверить нулевое число активных. Сбрасывать возраст в `Initialization` и возвращать просроченную пулю через провайдер. При попадании в кадре истечения срока возврат должен быть однократным. Повторно выданная пуля получает полный срок жизни.

### A04. В сетке накапливаются повторные ссылки и пропускаются клетки

[GridSystem](../Assets/Scripts/Logic/Services/Level/Survival/Grid/GridSystem.cs#L79) строит квадрат 10 × 10 с шагом 5. [Поиск свободной плитки](../Assets/Scripts/Logic/Services/Level/Survival/Grid/GridSystem.cs#L145) считает лишним всё дальше радиуса 25. Уже первая позиция (−25, −25) находится на расстоянии 35,36 от центра, хотя входит в квадрат. Её объект сразу перемещается к следующей позиции и повторно добавляется в список на строке 98. [Спавнер](../Assets/Scripts/Logic/Services/Level/Survival/Enemy/SurvivalLevelEnemySpawner.cs#L36) выбирает из этого списка, поэтому копии одной ссылки получают лишний вес.

| Модель последовательных вызовов | Записей | Разных объектов | Разных центров |
| --- | ---: | ---: | ---: |
| Старт в (0, 0) | 100 | 80 | 80 |
| Сдвиг на 5 по X | 121 | 80 | 80 |
| Десять сдвигов по 5 | 319 | 80 | 80 |

Расчёт воспроизводит порядок циклов X, Z из `GenerateGridOffsets`, выбор первого объекта вне радиуса, смену его позиции и добавление ссылки. Центры менялись после завершения предыдущей перестройки, без перемешивания. В Unity порядок могут менять `Shake` и пересечение асинхронных перестроек.

**Проверка.** Переиспользовать только объекты за пределами нового множества центров, добавлять в коллекцию только новые объекты. После сдвигов по обеим осям и возврата к началу ожидать ровно 100 уникальных ссылок и 100 требуемых позиций. Проверить также быстрый переход между клетками.

### A05. Настройки приостанавливают только часть игры

[SettingsPopupPresenter](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Presenters/SettingsPopupPresenter.cs#L24) вызывает [PauseService](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/PauseService.cs#L15), который обходит только `IPauseHandler`. Подписку снимают спавнер и наблюдатель врагов, цикл стрельбы получает отмену. [Полёт пули](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Unity/Projectiles/Projectile.cs#L57), [проверка попаданий](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Projectiles/ProjectilesCollisionSystem.cs#L31), [раздвигание врагов](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Survival/Enemy/EnemyCollisionSystem.cs#L53) и начатые замахи продолжаются. На уровне возможен урон при открытом окне настроек.

**Проверка.** Открыть окно за 100 мс до попадания и до удара, дождаться окончания обычных задержек. Проверить HP и позиции, затем дважды повторить паузу и выход из неё. Согласовать остановку всех игровых таймеров и обновлений через одно состояние паузы. Возобновление должно запускать каждый цикл ровно один раз.

### A06. Вспышка попадания сокращает интервал атак врага

[EnemyViewController.PostAttack](../Assets/Scripts/Logic/Unity/Enemy/EnemyViewController.cs#L41) сразу возвращается, если запущен эффект `Blink`. Именно этому методу [EnemyAttackProcessView](../Assets/Scripts/Logic/Services/Level/Attack/EnemyAttackProcessView.cs#L18) делегирует игровое ожидание. [Enemy.Attack](../Assets/Scripts/Logic/Unity/Enemy/Enemy.cs#L95) сразу снимает блокировку следующей атаки. В том же методе представления код анимации после безусловного `return` недостижим, что подтверждает предупреждение CS0162.

**Проверка.** Нанести 30 урона простому врагу через 250 мс после начала замаха. Вспышка на 300 мс перекрывает конец замаха. При непрерывном контакте второй удар возможен примерно на 0,8 с от начала первой атаки вместо 1,8 с. Вынести игровую задержку из визуального эффекта и сравнить интервалы с попаданием и без него.

### A07. На границе клеток можно пропустить попадание

[SurvivalLevelRectanglesProvider](../Assets/Scripts/Logic/Providers/Level/SurvivalLevelRectanglesProvider.cs#L58) берёт первую плитку, пересекаемую снарядом. Далее [поиск кандидатов](../Assets/Scripts/Logic/Providers/Level/RectanglesProvider.cs#L46) отбрасывает врагов, не пересекающих именно эту плитку. При общей координате Z и границе X = 2,5 пуля с центром 2,45 занимает [2,35…2,55], а враг с центром 2,94 занимает [2,54…3,34]. [Прямоугольники пересекаются](../Assets/Scripts/Utilities/Extensions/DataExtensions.cs#L11), но при выборе левой плитки враг в выборку не попадает.

**Проверка.** Повторить пример для двух порядков соседних клеток. Ожидать одно попадание в обоих случаях. Подходит прямой вызов `GetEnemyInRectangle` с прямоугольником пули, поскольку текущая реализация всё равно обходит всех живых врагов. Для пространственного индекса учитывать все затронутые клетки и удалять дубли.

### A08. Спавнер может сработать до готовности поля

[GridSystem](../Assets/Scripts/Logic/Services/Level/Survival/Grid/GridSystem.cs#L72) асинхронно загружает `grid_plane` и создаёт первую плитку. Спавнер независимо запускает таймер [с интервалом 0,5 с](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Data/GameSettings.cs#L21). Если `enemy_simple` готов раньше поля, [враг регистрируется до выбора позиции](../Assets/Scripts/Logic/Services/Level/Enemy/EnemySpawnerBase.cs#L81). [Вызов Shake](../Assets/Scripts/Logic/Services/Level/Survival/Grid/GridSystem.cs#L49) на пустом списке [бросает исключение](../Assets/Scripts/Utilities/Extensions/CollectionExtensions.cs#L97). До `ReInitialize` с восстановлением здоровья выполнение не доходит.

**Проверка.** Задержать только загрузку поля на 1–2 с. До готовности пропускать тик, получать валидную позицию до регистрации врага. В провайдере не должно быть врага с нулевым HP, после готовности спавн должен возобновиться.

### A09. Дескрипторы Addressables копятся между забегами

[ProjectContextInstaller](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Installers/ProjectContextInstaller.cs#L14) регистрирует общий экземпляр [AssetService](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/AssetService.cs#L40). Каждый вызов загрузки и создания дописывает дескриптор в `_cache`. Список очищается только в `Dispose` сервиса уровня проекта. На каждом попадании [создаётся эффект](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Projectiles/ProjectilesCollisionSystem.cs#L50), а [VfxService](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/VfxService.cs#L22) вызывает `Object.Destroy` через секунду без парного освобождения операции Addressables. [Повторное открытие окна](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/PopupSystem.cs#L22) также добавляет дескрипторы. Рост списка следует из кода, объём удерживаемой памяти не измерялся.

**Проверка.** Снять размер списка и число активных операций при входе, после 100 попаданий, десяти открытий настроек и трёх возвратов в меню. Развести владение общими ресурсами и экземплярами уровня. Для эффектов выдавать парный `ReleaseInstance` или использовать пул, исключить повторное освобождение при выгрузке. После завершения эффектов и выгрузки число операций должно вернуться к числу намеренно удерживаемых ресурсов.

### A10. При ошибке загрузки интерфейс не восстанавливается

[PlayButton](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/UI/Buttons/PlayButton.cs#L28) отключает кнопку и запускает переход без обработки ошибки. [SceneLoader](../Assets/Scripts/Logic/Services/SceneLoader.cs#L10) не возвращает интерфейсу управление при отказе и не проверяет итоговый статус операции. При отказе загрузки уровня игрок может остаться в меню с выключенной кнопкой. В [настройках](../Assets/Scripts/Logic/Presenters/SettingsPopupPresenter.cs#L24) игра ставится на паузу до загрузки, а возобновление привязано к закрытию ещё не созданного окна. Повторное нажатие во время загрузки не блокируется.

**Проверка.** Имитировать отказ загрузки отдельно для сцены и окна, затем успешный повтор и двойное нажатие при задержке. Отслеживать итог операции, возвращать кнопку и прежнее состояние паузы при отказе, допускать только один переход или одно открытие окна за раз.

### A11. Отставшие враги занимают лимит появления

[EnemyProvider](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Providers/Level/Enemies/EnemyProvider.cs#L14) учитывает всех живых независимо от расстояния. Герой быстрее простого противника. При долгом движении в одну сторону можно увести поле от преследователей. Начиная с 80 живых [шанс появления](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Providers/Level/Enemies/EnemySpawnSettingsProvider.cs#L41) по [настройкам](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Data/GameSettings.cs#L21) равен нулю. [Спавнер](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Enemy/EnemySpawnerBase.cs#L72) пропускает такую попытку при любом случайном числе больше нуля. Новые встречи практически прекращаются, старые враги продолжают обрабатываться.

**Проверка.** Разместить 80 живых противников позади за границей сетки и продолжать движение. Если требуется непрерывный поток, переносить отставших за пределы видимости впереди или возвращать в пул без награды. Проверить общий лимит, отсутствие фиктивных убийств и появление врагов вокруг движущегося героя.

### A12. В Canvas меню осталась ссылка на удалённый UIWindow

У объекта [Canvas](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scenes/MenuScene.unity#L436) сохранился компонент `1182299480`, на [строке 539](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scenes/MenuScene.unity#L539) он ссылается на GUID `2c8a8ac96ffaaee4685574fba73753ee`. В Git это `Assets/Scripts/UI/UIWindow.cs.meta`, удалённый в `01ccf82`. Актуальная [кнопка Play](../Assets/Prefabs/UI/Buttons/PlayButton.prefab#L306) имеет собственный скрипт, поэтому оснований считать меню полностью неработоспособным нет.

**Проверка.** Сверить прежнюю привязку командой `git show "01ccf82^:Assets/Scripts/UI/UIWindow.cs.meta"`. В Inspector проверить Canvas на Missing Script, удалить оставшийся компонент, сохранить сцену и убедиться, что Play загружает Survival один раз.

## Решения перед изменением баланса

При захвате цели [PlayerTargetObserver](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Hero/PlayerTargetObserver.cs#L14) сравнивает квадрат расстояния с 80. Фактический радиус равен √80 ≈ 8,94. У [простого дальнего оружия](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Data/GameEntities.cs#L71) задана дальность 25, [модель](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Data/Models/Attack/AttackModel.cs#L22) уже вычисляет квадрат 625. При расстоянии 10 противник остаётся вне автоприцеливания. Отдельный радиус захвата может быть намеренным. До изменения баланса определить, должен ли он следовать за дальностью оружия. При разных радиусах хранить оба параметра с явными единицами, при общем радиусе использовать `SqrAttackDistance`. Проверить дистанции 8,94, 10, 25 и чуть больше 25.

## Отключённый Defend

В `c185e52` кнопка [play defend](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scenes/MenuScene.unity#L658) отключена. Группа [DefendSceneObjects](../Assets/AddressableAssetsData/AssetGroups/DefendSceneObjects.asset#L18) регистрирует героя, а ключ сцены, который запрашивает [SceneLoader](../Assets/Scripts/Logic/Services/SceneLoader.cs#L25), среди адресов отсутствует. Эти препятствия относятся к возможному возвращению режима.

1. Перед включением кнопки проверить загрузку сцены по ключу и валидацию Zenject. [DefendLevelInstaller](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Installers/DefendLevelInstaller.cs#L44) не включает спавнер и регистрирует только `IDefendHeroesHolder`, хотя [DefendHeroDeathObserver](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Defend/DefendHeroDeathObserver.cs#L9) и [DamageSystem](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Services/Level/Attack/DamageSystem.cs#L17) запрашивают `IHeroHolder`. Если нужен один владелец, оба контракта должны разрешаться в один экземпляр.
2. [NetworkHeroesSpawner](https://github.com/IKaRus8/Survival/blob/fd78af1c181df0fb3181a66240c6e69f3b40f91c/Assets/Scripts/Logic/Unity/DefendLevel/NetworkHeroesSpawner.cs#L43) создаёт героя при серверном `OnNetworkSpawn` и там же устанавливает локальный `HeroRx`. В игровом коде не найден запуск хоста и клиента. Для приёмки проверить подключение второго клиента, владельца каждого героя, получение управления и восстановление после смерти. [Повторное создание героя](../Assets/Scripts/Logic/Services/Level/Defend/DefendHeroDeathObserver.cs#L13) закомментировано.

## Проверки и границы выводов

- **Ссылки на ассеты**. Сопоставлены GUID из 96 полей `m_Script` в четырёх сценах и 18 префабах из `Assets/Prefabs` и `Assets/Resources` с файлами `.meta` в Assets, Packages и локальном PackageCache. Единственное несовпадение описано в A12. Все 10 явных записей Addressables сопоставлены с файлами. Эта проверка не подтверждает наличие компонентов в собранных пакетах или корректность всех сериализованных полей.

- **C#**. Все 150 исходников `Assets/Scripts` совпали со списком файлов в локальном ответном файле Bee `Assembly-CSharp.rsp`. Отдельная компиляция Roslyn 5.6 с C# 9 во временный каталог завершилась с кодом 0. Использованы 136 символов компиляции из Bee, локальные ссылки на зависимости и модули установленной Unity `6000.7.1f1`. Из 390 ссылок после смены пути редактора были доступны 383, дополнительно потребовались `UnityEngine.ScriptingModule` и `UnityEngine.ManagedKernelModule`. Генераторы и анализаторы Unity не запускались. Сохранены подавления предупреждений из Bee.
- **Предупреждения**. CS0162 в [EnemyViewController.cs](../Assets/Scripts/Logic/Unity/Enemy/EnemyViewController.cs#L57) описано в A06. CS4014 в [DefendObjectDeathObserver.cs](../Assets/Scripts/Logic/Services/Level/Defend/DefendObjectDeathObserver.cs#L47) указывает на вызов `ShowPopup()` без ожидания. В активированном режиме следует дождаться показа и обработать отказ.
- **Unity**. В стандартной установке Hub отсутствуют версии из рабочей копии и HEAD. Чтобы не мигрировать проект, редактор на этой копии не запускался. Сборка Player, импорт из чистого каталога, Play Mode, фактическая длительность кадров и память не проверены. В репозитории есть тестовые компоненты Zenject и Unity Test Framework. Собственного набора игровых тестов и автоматизированной сборки не обнаружено.
- **Порядок регрессии**. Сначала проверить A01–A04 на изолированных данных, затем A05–A10 со StartScene и повторным входом. После этого провести длинный забег с профилировщиком и сценарием A11. A12 проверить перед сохранением меню. Тесты агентной системы относятся к документам и маршрутам работы, игровой код они не исполняют.
