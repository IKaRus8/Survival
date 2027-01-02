# SURV-7 · Выстроить границы сборок и инфраструктуры Survival

## Состояние

Статус: готово
Сейчас: —
Далее: закрыть карточку и влить PR #18 по поручению владельца.
Ревизия: codex/surv-7-assemblies 61bbe98427278310b5982a8030202938d09fbbdc, база develop 0ce2018c7877ea75c65c70d23c5995ce577142cc.

## Задача

Проблема: игровая часть и инструменты инспектора собираются в предопределённых сборках Unity. Ссылки на пакеты и граница ввода не выражены в графе.
Цель: по карточке SURV-7 и docs/project-architecture.md задать ацикличный граф с одной игровой сборкой и сохранить штатный запуск.
Границы: Assets/Scripts, идентификаторы сериализованных типов при необходимости, документация и тесты. Без изменения механики, GUID, ключей и доступности Defend.
Критерии: компиляция и состав сборок в Unity, ссылки сцен и префабов, StartScene → меню → Survival, ввод и Addressables.

## Preflight

D:/Work/Projects/Survival, чистая develop и origin/develop после fetch на 0ce2018c7877ea75c65c70d23c5995ce577142cc. Создана codex/surv-7-assemblies. Предыдущего активного и отложенного плана SURV-7 нет. Backlog.md 1.55.3 считает задачу готовой, SURV-6 и все её предпосылки Done. Доступны Editor 6000.7.1f1 и локальные тесты. Editor и импорт ведёт оркестратор через Unity Editor Gate.
Пары проверены через list_agent_models. Все исполнители gpt-6.2-sol в отдельном контексте. software_architect high для графа, qa_engineer high для сценариев и приёмки, unity_developer high для сборок и тестов, technical_writer medium для фиксации связей, code_reviewer high для независимой проверки.

## Решение до кода

StartSceneInstaller запускает GameBootstrapper. ProjectContextInstaller связывает ресурсы и навигацию. CommonLevelInstaller получает FloatingJoystick из иерархии в Survival и Defend. Компонент хранит состояние указателя и сбрасывает его при отпускании. MobileInput переносит Direction в XZ, HeroMoveSystem передаёт IInput.Direction в Move. Проверить направление и сброс при штатном входе, сохранить один Survival.asmdef и вынести Inspector из runtime.

## Шаги

- [x] P1 | Архитектор и QA сверяют граф и сценарии | Заданы ссылки, адаптер и объём прогона | Один Survival для игры, Editor для инспектора и тестов. Выбраны штатный запуск, прямой Defend и обход сериализованных объектов.
- [x] P2 | Разработчики после P1 вводят сборки и проверки, автор описывает границы | Состав и ссылки соответствуют архитектуре и сохраняют сериализацию | Survival.asmdef, Editor/Survival.Editor.asmdef, AssemblyBoundaryTests и раздел «Сборки и инфраструктура» в docs/project-architecture.md. В префабе заменено только имя сборки.
- [x] P3 | Независимый ревьюер и QA принимают P2 | Проверки Unity и ревью без блокирующих замечаний | code_reviewer принял граф, сценарии, префаб и удаление Enums.meta. qa_engineer подтвердил 6/6 тестов и три критерия по отчёту, см. «Проверки».
- [x] P4 | Оркестратор публикует принятую работу | Открытый PR в develop и результаты проверки GitHub | PR #18 открыт. Codex проверил 61bbe98 без замечаний, отдельных проверок CI нет.

## Решения

- D2 | агент | Поместить UI и Logic в Survival, переиспользовать MobileInput и IInput, изолировать Editor по платформе | Граф из docs/project-architecture.md и разбор software_architect, без переноса ассетов | сообщено

- D1 | пользователь | Свести проверки к одному целевому прогону без дублирования | Просьба о скорости и сценарии карточки | сообщено

## Вопросы и находки

- F1 | закрыто | При ограничении ссылок Roslyn не находил расширение HealOrb.cs:59 и ITickable в LevelTimerTests.cs:24 | — | Включены DOTween.Modules в Survival и Zenject-usage.dll в Survival.Editor.
- F2 | закрыто | Unity обнаружила оставшийся от переноса OrbTypes файл Data.Interfaces/Enums.meta | — | Unity удалила метаданные отсутствующего каталога при импорте. В HEAD поиск GUID 08bdf42a0dde41f3bdc08f6b156e302a по Assets, Packages и ProjectSettings дал только сам файл.

## Изменения плана

## Проверки

На базе 0ce2018 с правками P2 Unity 6000.7.1f1 через Unity Editor Gate, Windows, Addressables Use Asset Database по настройкам, -runTests -testPlatform EditMode. Logs/SURV7.expected совпал с Logs/SURV7.xml, Passed 6/6, пропусков нет, 19,36 с тестов, код выхода 0. Logs/SURV7.log подтверждает сборки Survival и Survival.Editor, прежние предупреждения CS4014 в DefendObjectDeathObserver.cs:47 и SceneContextRegistry при выгрузке.
AssemblyBoundaryTests проверили граф, четыре сцены, 19 префабов в Assets/Prefabs и ProjectContext, 12 ключей и исключение Defend из штатного входа. SurvivalBattlePlayModeTests.StartScene_HeroAutomaticallyHitsEnemiesBeforeAndAfterResume проверил меню, движение и остановку, попадания до и после Resume и повторный вход. ProjectilePoolPlayModeTests.DefendDirectEntryCreatesOneLocalHeroAndIssuesProjectile прошёл при прямом входе. События указателя переданы через UI. Отдельной сборки Player, ручного просмотра Inspector и проверки на устройстве не было.

## Передача

Владелец поручил влить https://github.com/IKaRus8/Survival/pull/18 в develop и закрыть SURV-7. После ревью 61bbe98 меняются только PLAN, его индекс и карточка. Применимы результаты 6/6 и независимого ревью.
