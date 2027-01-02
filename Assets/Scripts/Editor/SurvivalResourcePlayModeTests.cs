#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Core.Events;
using Core.Events.Interfaces;
using Core.ResourceLoader;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Interfaces;
using Data.Interfaces.Constants;
using Data.Interfaces.Models;
using Data.Interfaces.Models.Attack;
using Data.Models;
using Data.Models.Enemy;
using Features.Battle.Interfaces;
using Features.Enemies.Interfaces;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using Logic.Providers.Level.Enemies;
using Logic.Services;
using Logic.Services.Level;
using Logic.Services.Level.Enemy;
using Logic.Unity.Orbs;
using Logic.Unity.Player;
using NUnit.Framework;
using TMPro;
using UI.Buttons;
using UI.Input;
using UI.Popups;
using UI.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.EventSystems;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zenject;

public sealed class SurvivalResourcePlayModeTests
{
    private const string StartScenePath = "Assets/Scenes/StartScene.unity";
    private const string HealOrbPath = "Assets/Prefabs/Level/Orbs/HealOrb.prefab";
    private const string PreviousSceneKey = "SurvivalResourcePlayModeTests.PreviousScene";
    private const string RestoreSceneKey = "SurvivalResourcePlayModeTests.RestoreScene";
    private const string ControlledError = "SURV-10: управляемый отказ тестового префаба";
    private const string HeroLoadError = "SURV-10: управляемый отказ первой загрузки hero_simple";
    private static readonly Vector3 TestOrbPosition = new(70f, 0f, 70f);

    [UnitySetUp]
    public IEnumerator EnterFromStartScene()
    {
        Assert.That(EditorApplication.isPlaying, Is.False);
        var start = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartScenePath);
        Assert.That(start, Is.Not.Null, StartScenePath);

        SessionState.SetString(PreviousSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
        SessionState.SetBool(RestoreSceneKey, true);
        EditorSceneManager.playModeStartScene = start;
        bool reloadDomain = !EditorSettings.enterPlayModeOptionsEnabled ||
                            (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0;
        yield return new EnterPlayMode(reloadDomain);
    }

    [UnityTearDown]
    public IEnumerator RestoreEditor()
    {
        if (!SessionState.GetBool(RestoreSceneKey, false))
            yield break;

        var path = SessionState.GetString(PreviousSceneKey, "");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path)
            ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        SessionState.EraseString(PreviousSceneKey);
        SessionState.EraseBool(RestoreSceneKey);
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StartScene_PendingPrefabAndTwoReturnsToMenuReleaseCoreHandles()
    {
        yield return WaitFor("первое меню", AtMenu);
        var project = ProjectContext.Instance.Container;
        var resources = project.Resolve<IResourceLoadService>();
        var sceneLoader = project.Resolve<ISceneLoader>();
        var baseline = HandleCount(resources);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealOrbPath);
        Assert.That(prefab, Is.Not.Null);

        var key = "surv10_test_delayed_orb";
        using var provider = new DelayedProvider(key, prefab);
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            yield return EnterLevel();
            var services = Find<SceneContext>().Container;
            var scene = SceneManager.GetActiveScene();
            var orbs = services.Resolve<IOrbsProvider>();
            var spawner = services.Resolve<IOrbSpawner>();
            var loaded = HandleCount(resources);
            Assert.That(loaded, Is.GreaterThanOrEqualTo(baseline + 2), "Ожидаются дескрипторы героя и сетки.");
            Assert.That(Handles(resources).All(handle => handle.IsValid()), Is.True);
            TestContext.Progress.WriteLine($"Попытка {attempt}: дескрипторы Core в меню {baseline}, на уровне {loaded}");

            if (attempt == 1)
            {
                var before = Handles(resources).ToHashSet();
                var first = Observe(spawner.SpawnOrb(key, TestOrbPosition));
                var second = Observe(spawner.SpawnOrb(key, TestOrbPosition));
                Assert.That(HandleCount(resources), Is.EqualTo(loaded + 1), "Два спавна разделяют один дескриптор.");
                var delayed = Handles(resources).Single(handle => !before.Contains(handle));
                yield return WaitFor("управляемый провайдер получил префаб", () => provider.HasPending);
                Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Pending));
                Assert.That(orbs.Orbs, Is.Empty);

                var exit = services.Resolve<LevelMenuExit>().LoadMenuAsync();
                Assert.That(first.Status.IsCompleted() && second.Status.IsCompleted(), Is.True,
                    "Ожидания должны завершиться при выходе, ещё до выгрузки уровня.");
                Assert.That(first.GetAwaiter().GetResult(), Is.InstanceOf<OperationCanceledException>());
                Assert.That(second.GetAwaiter().GetResult(), Is.InstanceOf<OperationCanceledException>());
                yield return exit.ToCoroutine();
                provider.Succeed();
                yield return WaitFor("дескриптор завершённой поздней загрузки освобождён", () => !delayed.IsValid());
                Assert.That(orbs.Orbs, Is.Empty);
            }
            else
            {
                Assert.That(orbs.Orbs, Is.Empty, "В новую попытку попал орб старой сцены.");
                yield return CheckInputAndHealing(services);
                var enemy = services.Resolve<IEnemyProvider>().AliveEnemies.FirstOrDefault();
                if (enemy == null)
                {
                    yield return WaitFor("штатный враг появился", () => services.Resolve<IEnemyProvider>().AliveEnemies.Count > 0);
                    enemy = services.Resolve<IEnemyProvider>().AliveEnemies.First();
                }

                var facts = new List<EnemyDied>();
                services.Resolve<IEventBus>().Subscribe<EnemyDied>(facts.Add, services.Resolve<ILifetime>());
                enemy.TakeDamage(enemy.Health + 1f);
                yield return WaitFor("подтверждённая смерть врага", () => facts.Count > 0);
                Assert.That(facts, Has.Count.EqualTo(1));
                yield return sceneLoader.LoadMenuSceneAsync().ToCoroutine();
            }

            yield return WaitFor($"меню и исходные дескрипторы после выхода {attempt}",
                () => AtMenu() && !scene.isLoaded && HandleCount(resources) == baseline);
            TestContext.Progress.WriteLine($"Выход {attempt}: дескрипторы Core {HandleCount(resources)}, предыдущая сцена выгружена");
        }

        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator StartScene_FirstHeroLoadFailureAllowsAHealthyNextAttemptThroughSettings()
    {
        yield return WaitFor("первое меню", AtMenu);
        var project = ProjectContext.Instance.Container;
        var core = project.Resolve<IResourceLoadService>();
        var baseline = HandleCount(core);
        var resources = new FirstHeroLoadFailure(core);
        project.Rebind<IResourceLoadService>().FromInstance(resources).AsSingle();

        try
        {
            LogAssert.Expect(LogType.Exception, new Regex(HeroLoadError));
            yield return ClickPlay();
            yield return WaitFor("Survival обработал отказ первого запроса героя",
                () => AtSurvival() && resources.FirstLifetime is { IsOngoing: false });
            var firstScene = SceneManager.GetActiveScene();
            var firstHolder = Find<SceneContext>().Container.Resolve<IHeroHolder>();

            // Наблюдаем каждый кадр до открытия Settings, чтобы обнаружить автоматический повтор.
            var observationEnd = Time.realtimeSinceStartupAsDouble + 0.5;
            yield return WaitFor("проверка состояния уровня после отказа", () =>
            {
                Assert.That(resources.HeroRequests, Is.EqualTo(1));
                Assert.That(firstHolder.HeroRx.CurrentValue, Is.Null);
                Assert.That(HeroesIn(firstScene), Is.Empty, "После отказа остался экземпляр героя.");
                return Time.realtimeSinceStartupAsDouble >= observationEnd;
            });
            Assert.That(resources.FirstHandleWasValid, Is.True, "Core получил реальный дескриптор первого запроса.");
            yield return WaitFor("дескриптор первой загрузки освобождён до выхода", () =>
                !CoreOwners(core).Contains(resources.FirstLifetime) && !resources.FirstHandle.IsValid());

            yield return BackToMenuFromSettings();
            yield return WaitFor("первый уровень выгружен вместе со своими ресурсами",
                () => !firstScene.isLoaded && HandleCount(core) == baseline);
            Assert.That(resources.HeroRequests, Is.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<Hero>(FindObjectsInactive.Include), Is.Empty);

            yield return EnterLevel();
            var secondScene = SceneManager.GetActiveScene();
            var services = Find<SceneContext>().Container;
            var hero = services.Resolve<IHeroHolder>().HeroRx.CurrentValue;
            Assert.That(resources.HeroRequests, Is.EqualTo(2));
            Assert.That(HeroesIn(secondScene), Is.EqualTo(new[] { hero }));
            Assert.That(hero.Id, Is.EqualTo(Constants.Hero.Id.SimpleHero));
            Assert.That(hero.Health, Is.EqualTo(hero.Model.Health));

            var view = Find<LevelTimerView>();
            Assert.That(view, Is.Not.Null);
            TMP_Text timerText;
            using (var serializedView = new SerializedObject(view))
            {
                timerText = serializedView.FindProperty("_timerText")?.objectReferenceValue as TMP_Text;
            }
            Assert.That(timerText, Is.Not.Null, "HUD должен ссылаться на текст отсчёта.");

            var timer = services.Resolve<LevelTimer>();
            yield return WaitFor("HUD показывает текущее время новой попытки", () =>
            {
                var secondsLeft = (int)Math.Ceiling(timer.RemainingSeconds);
                return view.isActiveAndEnabled && timerText.isActiveAndEnabled &&
                       secondsLeft > 0 && timerText.text == secondsLeft.ToString();
            });
            yield return CheckInput(services, hero);
            Assert.That(HeroesIn(secondScene), Is.EqualTo(new[] { hero }));

            yield return BackToMenuFromSettings();
            yield return WaitFor("второй уровень выгружен вместе со своими ресурсами",
                () => !secondScene.isLoaded && HandleCount(core) == baseline);
            LogAssert.NoUnexpectedReceived();
        }
        finally
        {
            project.Rebind<IResourceLoadService>().FromInstance(core).AsSingle();
        }
    }

    [UnityTest]
    public IEnumerator CoreHandlesKeepSecondOwnerAndFailedSpawnCanRetry()
    {
        yield return WaitFor("первое меню", AtMenu);
        yield return EnterLevel();
        var services = Find<SceneContext>().Container;
        var resources = services.Resolve<IResourceLoadService>();
        var coreHandles = CoreOwners(resources);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealOrbPath);
        var sharedKey = "surv10_test_two_owners";
        using var shared = new DelayedProvider(sharedKey, prefab);
        using var firstOwner = new Lifetime();
        using var secondOwner = new Lifetime();
        var firstLoad = resources.LoadAsync<GameObject>(sharedKey, firstOwner);
        var secondLoad = resources.LoadAsync<GameObject>(sharedKey, secondOwner);
        var firstHandle = ((List<AsyncOperationHandle>)coreHandles[firstOwner]).Single();
        var secondHandle = ((List<AsyncOperationHandle>)coreHandles[secondOwner]).Single();
        yield return WaitFor("загрузка префаба двух владельцев", () => shared.HasPending);
        shared.Succeed();
        yield return WaitFor("оба владельца получили префаб", () => firstLoad.Status.IsCompleted() && secondLoad.Status.IsCompleted());
        Assert.That(firstLoad.GetAwaiter().GetResult(), Is.SameAs(prefab));
        Assert.That(secondLoad.GetAwaiter().GetResult(), Is.SameAs(prefab));

        firstOwner.Dispose();
        yield return WaitFor("Core убрал только первого владельца", () => !coreHandles.Contains(firstOwner));
        Assert.That(coreHandles.Contains(secondOwner), Is.True);
        Assert.That(secondHandle.IsValid(), Is.True);
        secondOwner.Dispose();
        yield return WaitFor("Core освободил общий дескриптор после второго владельца",
            () => !coreHandles.Contains(secondOwner) && !firstHandle.IsValid() && !secondHandle.IsValid());

        var key = "surv10_test_retry";
        using var retry = new DelayedProvider(key, prefab);
        var spawner = services.Resolve<IOrbSpawner>();
        var orbs = services.Resolve<IOrbsProvider>();
        var before = Handles(resources).ToHashSet();
        var failure = Observe(spawner.SpawnOrb(key, TestOrbPosition));
        var failedHandle = Handles(resources).Single(handle => !before.Contains(handle));
        yield return WaitFor("запрос префаба перед ошибкой", () => retry.HasPending);
        var previousHandler = ResourceManager.ExceptionHandler;
        try
        {
            ResourceManager.ExceptionHandler = (handle, error) =>
            {
                if (!error.ToString().Contains(ControlledError))
                    previousHandler?.Invoke(handle, error);
            };
            retry.Fail();
            yield return WaitFor("ошибка передана фабрике", () => failure.Status.IsCompleted());
            Assert.That(failure.GetAwaiter().GetResult()?.ToString(), Does.Contain(ControlledError));
            Assert.That(orbs.Orbs, Is.Empty);
        }
        finally
        {
            ResourceManager.ExceptionHandler = previousHandler;
        }

        var succeeding = Observe(spawner.SpawnOrb(key, TestOrbPosition));
        yield return WaitFor("повторный вызов загрузки", () => retry.HasPending);
        retry.Succeed();
        yield return WaitFor("успешный спавн после ошибки", () => succeeding.Status.IsCompleted());
        Assert.That(succeeding.GetAwaiter().GetResult(), Is.Null);
        Assert.That(orbs.Orbs.Single().Position, Is.EqualTo(TestOrbPosition));
        yield return WaitFor("Core снял failed handle до выхода из уровня",
            () => !Handles(resources).Contains(failedHandle) && !failedHandle.IsValid());
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator StartScene_OrbFromOneDeathHealsOnceAndFlightEndsWithAttempt()
    {
        yield return WaitFor("первое меню", AtMenu);
        var project = ProjectContext.Instance.Container;
        var original = project.Resolve<IGameSettings>();
        project.Rebind<IGameSettings>().FromInstance(new DropSettings(original)).AsSingle();
        try
        {
            yield return EnterLevel();
            var services = Find<SceneContext>().Container;
            var hero = services.Resolve<IHeroHolder>().HeroRx.CurrentValue;
            var orbs = services.Resolve<IOrbsProvider>();
            var enemies = services.Resolve<IEnemyRegistry>();
            services.ResolveAll<IPauseHandler>().OfType<EnemySpawnerBase>().Single().Pause();
            var max = hero.Model.Health;
            hero.TakeDamage(max * 0.3f);
            var deathPosition = hero.Position + Vector3.right * 0.5f;
            var enemy = new TestEnemy(deathPosition);
            Assert.That(enemies.TryRegister(enemy), Is.True);
            enemy.TakeDamage(enemy.Health);
            yield return WaitFor("сфера на месте смерти", () => orbs.Orbs.Count > 0);
            var drop = orbs.Orbs.Single();
            Assert.That(drop, Is.TypeOf<HealOrb>());
            Assert.That(drop.Position, Is.EqualTo(deathPosition));
            yield return WaitFor("однократное лечение", () => orbs.Orbs.Count == 0);
            Assert.That(hero.Health, Is.EqualTo(0.8f * max).Within(0.01f));

            hero.Heal(max * 0.15f);
            var spawner = services.Resolve<IOrbSpawner>();
            yield return spawner.SpawnOrb(Constants.Orbs.HealOrb, hero.Position).ToCoroutine();
            yield return WaitFor("лечение до максимума", () => orbs.Orbs.Count == 0);
            Assert.That(hero.Health, Is.EqualTo(max));
            hero.TakeDamage(max * 0.2f);
            yield return spawner.SpawnOrb(Constants.Orbs.HealOrb, hero.Position).ToCoroutine();
            var flying = (HealOrb)orbs.Orbs.Single();
            yield return WaitFor("начало полёта", () => flying.IsTaken);
            services.Resolve<IBattleRun>().RequestExit();
            Assert.That(orbs.Orbs, Is.Empty);
            yield return WaitFor("сфера уничтожена до выгрузки", () => flying == null);
            Assert.That(AtSurvival(), Is.True);
            Assert.That(hero.Health, Is.EqualTo(0.8f * max).Within(0.01f));
            yield return services.Resolve<LevelMenuExit>().LoadMenuAsync().ToCoroutine();
            yield return WaitFor("возврат в меню", AtMenu);
            yield return EnterLevel();
            var next = Find<SceneContext>().Container;
            next.ResolveAll<IPauseHandler>().OfType<EnemySpawnerBase>().Single().Pause();
            var freshHero = next.Resolve<IHeroHolder>().HeroRx.CurrentValue;
            freshHero.TakeDamage(max * 0.3f);
            yield return new WaitForSeconds(0.5f);
            Assert.That(freshHero.Health, Is.EqualTo(0.7f * max).Within(0.01f));
            Assert.That(next.Resolve<IOrbsProvider>().Orbs, Is.Empty);
            yield return BackToMenuFromSettings();
        }
        finally
        {
            project.Rebind<IGameSettings>().FromInstance(original).AsSingle();
        }
    }

    private sealed class DropSettings : IGameSettings
    {
        public IReadOnlyCollection<EnemySpawnSettings> SpawnSettings { get; }
        public OrbSpawnConfig OrbSpawnConfig { get; } = new(new OrbSpawnParameters(Constants.Orbs.HealOrb, 1f));
        public DropSettings(IGameSettings source) => SpawnSettings = source.SpawnSettings;
    }

    [UnityTest]
    public IEnumerator ConfirmedEnemyDeathPublishesItsPositionAndChecksDropOnlyOnce()
    {
        using var events = new EventBus();
        using var lifetime = new Lifetime();
        using var enemies = new EnemyProvider();
        var enemy = new TestEnemy(new Vector3(7, 0, 11));
        enemies.TryRegister(enemy);
        using var observer = new EnemyDeathObserver(enemies, events);
        var drops = new TestOrbSpawner();
        _ = new OrbSystem(new ControlledDrop(1f), events, drops, lifetime);
        var misses = new TestOrbSpawner();
        _ = new OrbSystem(new ControlledDrop(0f), events, misses, lifetime);
        var facts = new List<EnemyDied>();
        events.Subscribe<EnemyDied>(facts.Add, lifetime);

        var position = enemy.Position;
        enemy.TakeDamage(enemy.Health);
        yield return WaitFor("наблюдатель опубликовал смерть", () => facts.Count > 0);
        yield return null;
        yield return null;
        Assert.That(enemy.IsDead, Is.True);
        Assert.That(enemy.Position, Is.Not.EqualTo(position), "Двойник меняет позицию после смерти.");
        Assert.That(facts.Single().Position, Is.EqualTo(position));
        Assert.That(drops.Positions, Is.EqualTo(new[] { position }));
        Assert.That(misses.Positions, Is.Empty);

        lifetime.Dispose();
        events.Publish(new EnemyDied(Vector3.zero));
        Assert.That(drops.Positions, Has.Count.EqualTo(1));
        Assert.That(facts, Has.Count.EqualTo(1));
    }

    private static IEnumerator CheckInputAndHealing(DiContainer services)
    {
        var hero = services.Resolve<IHeroHolder>().HeroRx.CurrentValue;
        yield return CheckInput(services, hero);
        var health = hero.Model.Health;
        hero.TakeDamage(health * 0.2f);
        var wounded = hero.Health;
        Assert.That(wounded, Is.LessThan(health));
        yield return services.Resolve<IOrbSpawner>().SpawnOrb(Constants.Orbs.HealOrb, hero.Position).ToCoroutine();
        yield return WaitFor("подобранный орб вылечил 10% максимального здоровья",
            () => Mathf.Approximately(hero.Health, wounded + health * 0.1f));
        Assert.That(services.Resolve<IOrbsProvider>().Orbs.Any(orb => orb.IsTaken), Is.False);
    }

    private static IEnumerator CheckInput(DiContainer services, IHero hero)
    {
        var joystick = Find<FloatingJoystick>();
        var canvas = joystick.GetComponentInParent<Canvas>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var center = RectTransformUtility.WorldToScreenPoint(camera, joystick.transform.position);
        var gesture = new PointerEventData(EventSystem.current)
        {
            pointerId = 81,
            button = PointerEventData.InputButton.Left,
            position = center
        };
        var start = hero.Position;
        joystick.OnPointerDown(gesture);
        try
        {
            gesture.position += Vector2.right * 25;
            joystick.OnDrag(gesture);
            yield return WaitFor("герой сдвинулся вправо со штатным вводом", () => hero.Position.x > start.x + 0.01f);
            Assert.That(joystick.Direction.x, Is.GreaterThan(0f));
        }
        finally
        {
            joystick.OnPointerUp(gesture);
        }

        yield return WaitFor("отпускание сбросило ввод", () => services.Resolve<IInput>().Direction == Vector3.zero);
    }

    private static IEnumerator EnterLevel()
    {
        yield return ClickPlay();
        yield return WaitFor("герой и первая плоскость Survival", () =>
        {
            if (!AtSurvival())
                return false;

            var services = Find<SceneContext>()?.Container;
            return services?.TryResolve<IHeroHolder>()?.HeroRx.CurrentValue != null &&
                   services.Resolve<IGridSystem>().Grid.Count > 0;
        });
    }

    private static IEnumerator ClickPlay() =>
        WaitFor("нажать Play в MenuScene", () => AtMenu() && Click(Find<PlayButton>()?.GetComponent<Button>()));

    private static IEnumerator BackToMenuFromSettings()
    {
        yield return WaitFor("нажать Settings", () => Click(Find<SettingsButton>()?.GetComponent<Button>()));
        yield return WaitFor("нажать Back to menu в Settings", () =>
        {
            var popup = Find<SettingsPopup>();
            return popup != null &&
                   Click(popup.GetComponentsInChildren<Button>().Single(button => button.name == "BackToMenuButton"));
        });
        yield return WaitFor("кнопка Settings вернула в MenuScene", AtMenu);
    }

    private static bool Click(Button button)
    {
        var eventSystem = EventSystem.current;
        if (button == null || !button.isActiveAndEnabled || !button.IsInteractable() ||
            eventSystem == null || !eventSystem.isActiveAndEnabled)
            return false;

        var pointer = new PointerEventData(eventSystem) { button = PointerEventData.InputButton.Left };
        return ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    private static Hero[] HeroesIn(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Hero>(true)).ToArray();

    private static bool AtMenu() => SceneManager.GetActiveScene().name == Constants.Scenes.MenuScene;

    private static bool AtSurvival() => SceneManager.GetActiveScene().name == Constants.Scenes.SurvivalLevelScene;

    private static T Find<T>() where T : Component => UnityEngine.Object.FindAnyObjectByType<T>();

    private static IEnumerator WaitFor(string description, Func<bool> condition)
    {
        var deadline = Time.realtimeSinceStartupAsDouble + 12;
        while (!condition())
        {
            Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), description);
            yield return null;
        }
    }

    private static async UniTask<Exception> Observe(UniTask task)
    {
        try
        {
            await task;
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    private static IDictionary CoreOwners(IResourceLoadService resources)
    {
        Assert.That(resources, Is.TypeOf<ResourcesLoadService>());
        var field = typeof(ResourcesLoadService).GetField("_handles", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.That(field, Is.Not.Null, "Формат реестра ResourcesLoadService из Core v2.0.0 изменился.");
        return (IDictionary)field.GetValue(resources);
    }

    private static IEnumerable<AsyncOperationHandle> Handles(IResourceLoadService resources) =>
        CoreOwners(resources).Values.Cast<List<AsyncOperationHandle>>().SelectMany(handles => handles);

    private static int HandleCount(IResourceLoadService resources) => Handles(resources).Count();

    private sealed class FirstHeroLoadFailure : IResourceLoadService
    {
        private readonly IResourceLoadService _inner;

        public int HeroRequests { get; private set; }
        public ILifetime FirstLifetime { get; private set; }
        public AsyncOperationHandle FirstHandle { get; private set; }
        public bool FirstHandleWasValid { get; private set; }

        public FirstHeroLoadFailure(IResourceLoadService inner) => _inner = inner;

        public async UniTask<T> LoadAsync<T>(string key, ILifetime lifetime)
        {
            if (key != Constants.Hero.Id.SimpleHero || ++HeroRequests != 1)
                return await _inner.LoadAsync<T>(key, lifetime);

            FirstLifetime = lifetime;
            await _inner.LoadAsync<T>(key, lifetime);
            FirstHandle = ((List<AsyncOperationHandle>)CoreOwners(_inner)[lifetime]).Single();
            FirstHandleWasValid = FirstHandle.IsValid();
            throw new InvalidOperationException(HeroLoadError);
        }

        public UniTask<T> LoadAsync<T>(AssetReference reference, ILifetime lifetime) => _inner.LoadAsync<T>(reference, lifetime);
        public UniTask<T> LoadWithComponentAsync<T>(string key, ILifetime lifetime) where T : Component =>
            _inner.LoadWithComponentAsync<T>(key, lifetime);
        public UniTask<T> LoadWithComponentAsync<T>(AssetReference reference, ILifetime lifetime) where T : Component =>
            _inner.LoadWithComponentAsync<T>(reference, lifetime);
        public UniTask<T> LoadAndReleaseAsync<T>(string key) => _inner.LoadAndReleaseAsync<T>(key);
        public UniTask<T> LoadAndReleaseAsync<T>(AssetReference reference) => _inner.LoadAndReleaseAsync<T>(reference);
    }

    private sealed class DelayedProvider : ResourceProviderBase, IDisposable
    {
        private readonly ResourceLocationMap _locator;
        private readonly GameObject _prefab;
        private ProvideHandle? _pending;

        public bool HasPending => _pending.HasValue;

        public DelayedProvider(string key, GameObject prefab)
        {
            m_ProviderId = key + ".provider";
            _prefab = prefab;
            _locator = new ResourceLocationMap(key);
            _locator.Add(key, new ResourceLocationBase(key, key, ProviderId, typeof(GameObject)));
            Addressables.ResourceManager.ResourceProviders.Add(this);
            Addressables.AddResourceLocator(_locator);
        }

        public override void Provide(ProvideHandle handle)
        {
            Assert.That(_pending.HasValue, Is.False);
            _pending = handle;
        }

        public void Succeed() => Complete(_prefab, true, null);

        public void Fail() => Complete(null, false, new InvalidOperationException(ControlledError));

        private void Complete(GameObject asset, bool succeeded, Exception error)
        {
            var handle = _pending.Value;
            _pending = null;
            handle.Complete(asset, succeeded, error);
        }

        public void Dispose()
        {
            if (HasPending)
                Succeed();

            Addressables.RemoveResourceLocator(_locator);
            Addressables.ResourceManager.ResourceProviders.Remove(this);
        }
    }

    private sealed class ControlledDrop : IOrbSpawnConfigProvider
    {
        public OrbSpawnConfig Config { get; }

        public ControlledDrop(float chance) =>
            Config = new OrbSpawnConfig(new OrbSpawnParameters(Constants.Orbs.HealOrb, chance));
    }

    private sealed class TestOrbSpawner : IOrbSpawner
    {
        public List<Vector3> Positions { get; } = new();

        public UniTask SpawnOrb(string orbId, Vector3 position)
        {
            Assert.That(orbId, Is.EqualTo(Constants.Orbs.HealOrb));
            Positions.Add(position);
            return UniTask.CompletedTask;
        }
    }

    private sealed class TestEnemy : IEnemy
    {
        public string Id => "test_enemy";
        public bool IsAttack => false;
        public IEnemyModel Model => null;
        public IAttackModel EnemyAttackModel => null;
        public bool Active => !IsDead;
        public float Health { get; private set; } = 10f;
        public bool IsDead { get; private set; }
        public Vector3 Position { get; private set; }

        public TestEnemy(Vector3 position) => Position = position;
        public void TakeDamage(float damage) => Health -= damage;
        public void Heal(float healAmount) => throw new NotSupportedException();
        public void Initialize(IEnemyModel model, IAttackModel attackModel) => throw new NotSupportedException();
        public void ReInitialize() => throw new NotSupportedException();
        public void Move(Vector3 offset) => throw new NotSupportedException();
        public void MoveTo(Vector3 position) => throw new NotSupportedException();
        public void Rotate(Vector3 direction) => throw new NotSupportedException();
        public UniTask AttackPrepare() => throw new NotSupportedException();
        public UniTask Attack() => throw new NotSupportedException();

        public UniTask Die()
        {
            IsDead = true;
            Position = Vector3.zero;
            return UniTask.CompletedTask;
        }
    }
}
#endif
