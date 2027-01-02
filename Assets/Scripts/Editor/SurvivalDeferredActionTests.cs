#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Core.Events;
using Core.ResourceLoader;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Data.Interfaces.Enums;
using Data.Interfaces.Models;
using Data.Interfaces.Models.Attack;
using Data.Models;
using Data.Models.Attack;
using Features.Battle.Services;
using Features.Combat.Services;
using Features.Levels.Data.Models;
using Features.Levels.Interfaces;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using Logic.Providers.Level;
using Logic.Providers.Level.Enemies;
using Logic.Services.Level;
using Logic.Services.Level.Enemy;
using Logic.Unity.Orbs;
using Logic.Unity.Player;
using NUnit.Framework;
using R3;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class SurvivalDeferredActionTests
{
    private const string PreviousSceneKey = "SurvivalDeferredActionTests.PreviousStart";
    private const string RestoreSceneKey = "SurvivalDeferredActionTests.RestoreStart";

    [UnitySetUp]
    public IEnumerator EnterFromStartScene()
    {
        var start = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/StartScene.unity");
        Assert.That(start, Is.Not.Null);
        SessionState.SetString(PreviousSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
        SessionState.SetBool(RestoreSceneKey, true);
        EditorSceneManager.playModeStartScene = start;
        var reloadDomain = !EditorSettings.enterPlayModeOptionsEnabled ||
                           (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0;
        yield return new EnterPlayMode(reloadDomain);
        yield return Until(() => SceneManager.GetActiveScene().name == Constants.Scenes.MenuScene, "стартовое меню");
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
    public IEnumerator EnemyPreparationCannotHitAcrossPauseAndDisposedObserverStopsUpdating()
    {
        using var state = new Attempt();
        using var enemies = new EnemyProvider();
        var enemy = new ControlledEnemy();
        enemies.TryRegister(enemy);
        var combat = new CombatService(state, enemies, state.Run);
        using var observer = new EnemyStatesObserver(enemies, state, combat, state.Lifetime, state.Run);

        yield return Until(() => enemy.IsAttack, "начало первой подготовки");
        observer.Pause();
        enemy.FinishPreparation();
        Assert.That(state.Hero.Health, Is.EqualTo(100f), "В Settings прошёл отложенный удар.");

        observer.Resume();
        yield return Until(() => enemy.IsAttack, "подготовка после Resume");
        observer.Pause();
        observer.Resume();
        observer.Resume();
        enemy.FinishPreparation();
        Assert.That(state.Hero.Health, Is.EqualTo(100f), "Resume пропустил удар из прежнего цикла.");

        yield return Until(() => enemy.IsAttack, "новая подготовка после второго Resume");
        enemy.FinishPreparation();
        Assert.That(state.Hero.Health, Is.EqualTo(90f));
        Assert.That(enemy.PositionReadFrames.Distinct().Count(), Is.EqualTo(enemy.PositionReadFrames.Count));

        yield return Until(() => enemy.IsAttack, "подготовка перед Dispose");
        observer.Dispose();
        enemy.FinishPreparation();
        state.SetHero(null);
        state.SetHero(state.Hero);
        observer.Resume();
        var reads = enemy.PositionReadFrames.Count;
        yield return null;
        yield return null;
        Assert.That(state.Hero.Health, Is.EqualTo(90f));
        Assert.That(enemy.PositionReadFrames, Has.Count.EqualTo(reads));
    }

    [UnityTest]
    public IEnumerator EnemyPreparationCannotHitAfterExitOrDestroyedTarget()
    {
        foreach (var leave in new[] { true, false })
        {
            using var state = new Attempt();
            using var enemies = new EnemyProvider();
            var enemy = new ControlledEnemy();
            enemies.TryRegister(enemy);
            var combat = new CombatService(state, enemies, state.Run);
            using var observer = new EnemyStatesObserver(enemies, state, combat, state.Lifetime, state.Run);
            yield return Until(() => enemy.IsAttack, "подготовка перед уходом или уничтожением цели");

            if (leave)
                state.Run.RequestExit();
            else
            {
                Object.Destroy(state.Hero.gameObject);
                yield return Until(() => state.Hero == null, "уничтожение цели");
            }

            enemy.FinishPreparation();
            Assert.That(state.Hero.Health, Is.EqualTo(100f));
        }
    }

    [UnityTest]
    public IEnumerator OrbCompletedDuringPauseHealsOnceOnlyIfAttemptResumes()
    {
        foreach (var boundary in new[] { "Resume", "Exit", "Victory", "Dispose", "Scene" })
        {
            using var state = new Attempt();
            using var enemies = new EnemyProvider();
            var combat = new CombatService(state, enemies, state.Run);
            state.Hero.TakeDamage(30f);
            var orbs = new OrbsProvider();
            var orb = new ControlledOrb();
            orbs.AddOrb(orb);
            using var taker = new OrbTaker(orbs, state, combat, state.Lifetime, state.Run);
            yield return Until(() => orb.IsTaken, "начало подбора сферы");

            taker.Pause();
            orb.FinishFlight();
            yield return null;
            Assert.That(state.Hero.Health, Is.EqualTo(70f), boundary);
            Assert.That(orbs.Orbs, Is.Empty, boundary);

            switch (boundary)
            {
                case "Exit":
                    state.Run.RequestExit();
                    break;
                case "Victory":
                    state.Run.ReportTimeExpired(Time.frameCount);
                    state.Run.AdvanceFrame(Time.frameCount + 1);
                    break;
                case "Dispose":
                    taker.Dispose();
                    break;
                case "Scene":
                    state.Lifetime.Dispose();
                    break;
            }

            taker.Resume();
            taker.Resume();
            yield return null;
            yield return null;
            Assert.That(state.Hero.Health, Is.EqualTo(boundary == "Resume" ? 80f : 70f), boundary);
        }
    }

    [UnityTest]
    public IEnumerator DestroyedHealOrbCancelsUnfinishedFlight()
    {
        var orbObject = new GameObject("Проверка уничтожения сферы");
        try
        {
            var orb = orbObject.AddComponent<HealOrb>();
            var flight = orb.FlyTo(Vector3.forward).SuppressCancellationThrow();
            Object.Destroy(orbObject);
            yield return Until(() => flight.GetAwaiter().IsCompleted, "завершение прерванного полёта");
            Assert.That(flight.GetAwaiter().GetResult(), Is.True);
        }
        finally
        {
            if (orbObject != null)
                Object.Destroy(orbObject);
        }
    }

    private static IEnumerator Until(Func<bool> predicate, string condition)
    {
        var deadline = Time.realtimeSinceStartupAsDouble + 15d;
        while (!predicate() && Time.realtimeSinceStartupAsDouble < deadline)
            yield return null;
        Assert.That(predicate(), Is.True, condition);
    }

    private sealed class Attempt : IHeroHolder, ILevelRunSpecSource, IDisposable
    {
        private readonly EventBus _events = new();
        private readonly ReactiveProperty<IHero> _hero = new();
        public readonly Lifetime Lifetime = new();
        public Hero Hero { get; }
        public BattleRun Run { get; }
        public ReadOnlyReactiveProperty<IHero> HeroRx => _hero;

        public Attempt()
        {
            Hero = new GameObject("Герой проверки отложенного действия").AddComponent<Hero>();
            Hero.Initialize(new HeroModel("test", 100f, 0f, "test"), new MeleeAttackModel("test", 10f, 1f, 5f));
            SetHero(Hero);
            Run = new BattleRun(this, _events);
        }

        public LevelRunSpec TakeSpec() => new("test", 120);
        public void SetHero(IHero hero) => _hero.Value = hero;
        public void HeroDie() => SetHero(null);

        public void Dispose()
        {
            Run.Dispose();
            Lifetime.Dispose();
            _hero.Dispose();
            _events.Dispose();
            if (Hero != null)
                Object.Destroy(Hero.gameObject);
        }
    }

    private sealed class ControlledEnemy : IEnemy
    {
        private UniTaskCompletionSource _preparation;
        public List<int> PositionReadFrames { get; } = new();
        public Vector3 Position
        {
            get
            {
                PositionReadFrames.Add(Time.frameCount);
                return Vector3.zero;
            }
        }

        public string Id => "test";
        public float Health => 100f;
        public bool IsDead => false;
        public bool IsAttack => _preparation != null;
        public bool Active => true;
        public IEnemyModel Model => null;
        public IAttackModel EnemyAttackModel { get; } = new MeleeAttackModel("test", 10f, 1f, 5f);

        public void FinishPreparation() => _preparation.TrySetResult();
        public UniTask AttackPrepare() => (_preparation = new UniTaskCompletionSource()).Task;
        public UniTask Attack()
        {
            _preparation = null;
            return UniTask.CompletedTask;
        }

        public void Initialize(IEnemyModel model, IAttackModel attackModel) => throw new NotSupportedException();
        public void ReInitialize() => throw new NotSupportedException();
        public void Move(Vector3 offset) => throw new NotSupportedException();
        public void MoveTo(Vector3 newPosition) => throw new NotSupportedException();
        public void Rotate(Vector3 direction) => throw new NotSupportedException();
        public void TakeDamage(float damage) => throw new NotSupportedException();
        public void Heal(float amount) => throw new NotSupportedException();
        public UniTask Die() => throw new NotSupportedException();
    }

    private sealed class ControlledOrb : IOrb
    {
        private readonly UniTaskCompletionSource _flight = new();
        public OrbTypes OrbType => OrbTypes.Heal;
        public bool IsTaken { get; private set; }
        public Vector3 Position => Vector3.zero;

        public void FinishFlight() => _flight.TrySetResult();
        public UniTask FlyTo(Vector3 position)
        {
            IsTaken = true;
            return _flight.Task;
        }

        public void MoveTo(Vector3 position) => throw new NotSupportedException();
        public void DestroyOrb() => throw new NotSupportedException();
    }
}
#endif
