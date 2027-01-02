#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Text.RegularExpressions;
using Core.Events;
using Core.ResourceLoader;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Data.Interfaces.Models;
using Data.Interfaces.Models.Attack;
using Data.Models.Attack;
using Features.Battle.Services;
using Features.Combat.Services;
using Features.Levels.Data.Models;
using Features.Levels.Interfaces;
using Logic.Interfaces.Providers.Level.Projectiles;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Projectiles;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using Logic.Providers.Level;
using Logic.Providers.Level.Enemies;
using Logic.Providers.Level.Projectiles;
using Logic.Services.Level.Enemy;
using Logic.Services.Level.Hero;
using Logic.Services.Level.Projectiles;
using Logic.Unity.Player;
using Logic.Unity.Projectiles;
using NUnit.Framework;
using R3;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Zenject;
using Object = UnityEngine.Object;

public sealed class ProjectilePoolPlayModeTests
{
    private const string DefendPath = "Assets/Scenes/DefendLevelScene.unity";
    private const string PreviousStartKey = "ProjectilePoolPlayModeTests.PreviousStart";
    private const string RestoreStartKey = "ProjectilePoolPlayModeTests.RestoreStart";
    private static readonly RangeAttackModel Shot = new("test", 11f, 1f, 10f, 0f, "hit");

    [UnitySetUp]
    public IEnumerator EnterDefend()
    {
        var start = AssetDatabase.LoadAssetAtPath<SceneAsset>(DefendPath);
        Assert.That(start, Is.Not.Null);
        SessionState.SetString(PreviousStartKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
        SessionState.SetBool(RestoreStartKey, true);
        EditorSceneManager.playModeStartScene = start;
        var reloadDomain = !EditorSettings.enterPlayModeOptionsEnabled ||
                           (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0;
        yield return new EnterPlayMode(reloadDomain);
    }

    [UnityTearDown]
    public IEnumerator RestoreEditor()
    {
        if (!SessionState.GetBool(RestoreStartKey, false))
            yield break;

        var path = SessionState.GetString(PreviousStartKey, "");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path)
            ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        SessionState.EraseString(PreviousStartKey);
        SessionState.EraseBool(RestoreStartKey);
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator DelayedReadinessRejectsPausedChangedDeadAndLeavingAttacks()
    {
        foreach (var trigger in new[] { Trigger.Pause, Trigger.ChangeTarget, Trigger.TargetDeath, Trigger.TargetRespawn, Trigger.Exit })
        {
            using var fixture = new PoolFixture();
            var target = new EnemyStub(Vector3.forward);
            var nextTarget = new EnemyStub(Vector3.right);
            Assert.That(fixture.Enemies.TryRegister(target), Is.True);
            Assert.That(fixture.Enemies.TryRegister(nextTarget), Is.True);
            fixture.State.SetTarget(target);
            using var attack = fixture.StartAttack();
            yield return WaitFor(() => fixture.Fabric.Requests.Count == 1, $"{trigger}: первая атака ожидает загрузку");
            var original = fixture.Fabric.Requests.Single();

            switch (trigger)
            {
                case Trigger.Pause:
                    attack.Pause();
                    attack.Resume();
                    attack.Resume();
                    break;
                case Trigger.ChangeTarget:
                    fixture.State.SetTarget(nextTarget);
                    fixture.State.SetTarget(target);
                    break;
                case Trigger.TargetDeath:
                    target.TakeDamage(target.Health);
                    break;
                case Trigger.TargetRespawn:
                    using (var deaths = new EnemyDeathObserver(fixture.Enemies, fixture.Events))
                    {
                        var previousLife = fixture.Enemies.GetActivation(target);
                        Assert.That(previousLife, Is.GreaterThan(0));
                        target.TakeDamage(target.Health);
                        yield return WaitFor(() => target.IsDead, "подтверждение смерти перед повторной регистрацией");
                        target.ReInitialize();
                        Assert.That(fixture.Enemies.TryRegister(target), Is.True);
                        var newLife = fixture.Enemies.GetActivation(target);
                        Assert.That(newLife, Is.GreaterThan(0).And.Not.EqualTo(previousLife));
                        Assert.That(original.Token.IsCancellationRequested, Is.False);
                    }
                    break;
                case Trigger.Exit:
                    fixture.Run.RequestExit();
                    attack.Resume();
                    break;
            }

            if (trigger is Trigger.Pause or Trigger.ChangeTarget or Trigger.Exit)
                Assert.That(original.Token.IsCancellationRequested, Is.True, trigger.ToString());

            fixture.Resources.Succeed(fixture.Prefab);
            yield return WaitFor(() => original.Completed, $"{trigger}: завершение первого запроса");
            Assert.That(original.Fired, Is.False, trigger.ToString());

            if (trigger == Trigger.Exit)
            {
                using var nextAttempt = new PoolFixture();
                Assert.That(nextAttempt.Enemies.TryRegister(nextTarget), Is.True);
                nextAttempt.State.SetTarget(nextTarget);
                using var nextAttack = nextAttempt.StartAttack();
                nextAttempt.Resources.Succeed(nextAttempt.Prefab);
                yield return WaitFor(() => nextAttempt.Pool.ActiveProjectiles.Count == 1, "выстрел в новой попытке");
                Assert.That(fixture.Fabric.Requests.Count, Is.EqualTo(1));
                Assert.That(fixture.Pool.ActiveProjectiles, Is.Empty);
                continue;
            }

            if (trigger == Trigger.TargetDeath)
            {
                Assert.That(fixture.Pool.ActiveProjectiles, Is.Empty);
                fixture.State.SetTarget(nextTarget);
            }

            yield return WaitFor(() => fixture.Pool.ActiveProjectiles.Count == 1, $"{trigger}: следующая атака");
            Assert.That(fixture.Fabric.Requests.Count, Is.EqualTo(2));
            Assert.That(fixture.Fabric.Requests[1].Fired, Is.True);
        }
    }

    [UnityTest]
    public IEnumerator CollisionReturnsOnceAndReissuedShotMovesWithNewParametersAndFullLifetime()
    {
        using var fixture = new PoolFixture();
        fixture.Resources.Succeed(fixture.Prefab);
        var firstShot = fixture.Pool.SpawnAsync(Shot, () => (Vector3.zero, Vector3.forward), default);
        yield return WaitFor(() => firstShot.GetAwaiter().IsCompleted, "готовность Core и первый выстрел");
        Assert.That(firstShot.GetAwaiter().GetResult(), Is.True);
        var first = fixture.Pool.ActiveProjectiles.Single();
        var instance = fixture.ActiveInstance();
        var firstIssuedAt = Time.timeAsDouble;
        yield return WaitFor(() => Time.timeAsDouble >= firstIssuedAt + 1d, "первая выдача расходует часть времени жизни");

        var enemy = new EnemyStub(Vector3.zero);
        Assert.That(fixture.Enemies.TryRegister(enemy), Is.True);
        var returnedDuringDamage = true;
        enemy.Damaged = () => returnedDuringDamage = fixture.Pool.TryFinish(first, null);
        using var collisions = fixture.StartCollisions();
        yield return WaitFor(() => fixture.Pool.ActiveProjectiles.Count == 0, "возврат после попадания");
        Assert.That(enemy.HitCount, Is.EqualTo(1));
        Assert.That(enemy.Health, Is.EqualTo(100f - Shot.Damage));
        Assert.That(fixture.Vfx.Count, Is.EqualTo(1));
        Assert.That(fixture.Vfx.Id, Is.EqualTo(Shot.DestroyVfx));
        Assert.That(fixture.Vfx.Position, Is.EqualTo(Vector3.zero));

        Assert.That(returnedDuringDamage, Is.False);
        Assert.That(fixture.Pool.TryFinish(first, null), Is.False);
        var next = new RangeAttackModel("next", 27f, 1f, 10f, 9f, "next_hit");
        var start = Vector3.right * 3;
        var issuedAt = Time.timeAsDouble;
        var reused = fixture.Pool.SpawnAsync(next, () => (start, start + Vector3.right), default);
        Assert.That(reused.GetAwaiter().IsCompleted, Is.True);
        Assert.That(reused.GetAwaiter().GetResult(), Is.True);
        var second = fixture.Pool.ActiveProjectiles.Single();
        Assert.That(fixture.ActiveInstance(), Is.SameAs(instance));
        Assert.That(second, Is.Not.SameAs(first));
        Assert.That(second.Damage, Is.EqualTo(next.Damage));
        Assert.That(second.DestroyVfxId, Is.EqualTo(next.DestroyVfx));
        Assert.That(second.Position, Is.EqualTo(start));
        Assert.That(instance.Speed, Is.EqualTo(next.ProjectileSpeed));
        Assert.That(first.IsExpired, Is.True);
        Assert.That(second.IsExpired, Is.False);
        Assert.That(fixture.Combat.TryHit(first, enemy), Is.False);
        Assert.That(fixture.Pool.TryFinish(first, _ => Assert.Fail("Вызван обработчик старой активации")), Is.False);
        Assert.That(fixture.Pool.ActiveProjectiles.Single(), Is.SameAs(second));

        yield return WaitFor(() => second.Position != start, "движение после повторной выдачи");
        Assert.That(second.Position.x, Is.GreaterThan(start.x));
        Assert.That(second.Position.z, Is.EqualTo(start.z));

        yield return WaitFor(() => fixture.Pool.ActiveProjectiles.Count == 0, "естественный возврат при промахе");
        Assert.That(Time.timeAsDouble - issuedAt,
            Is.InRange(next.ProjectileLifeTime - 0.001d, next.ProjectileLifeTime + 1d));
        Assert.That(enemy.HitCount, Is.EqualTo(1));
        Assert.That(fixture.Vfx.Count, Is.EqualTo(1));
        Assert.That(fixture.Pool.TryFinish(second, null), Is.False);
        Assert.That(instance.gameObject.activeSelf, Is.False);

        var reissued = fixture.Pool.SpawnAsync(Shot, () => (start, start + Vector3.right), default);
        Assert.That(reissued.GetAwaiter().GetResult(), Is.True);
        var third = fixture.Pool.ActiveProjectiles.Single();
        Assert.That(fixture.ActiveInstance(), Is.SameAs(instance));
        var spare = fixture.Pool.SpawnAsync(Shot, () => (start, start + Vector3.right), default);
        Assert.That(spare.GetAwaiter().GetResult(), Is.True);
        Assert.That(fixture.Root.GetComponentsInChildren<Projectile>().Length, Is.EqualTo(2));

        Assert.Throws<InvalidOperationException>(() => fixture.Pool.TryFinish(third, _ => throw new InvalidOperationException()));
        Assert.That(fixture.Pool.TryFinish(third, null), Is.False);
        Assert.That(instance.gameObject.activeSelf, Is.False);
        Assert.That(fixture.Pool.ActiveProjectiles.Count, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator CollisionReturnsExpiredAndEndedShotsWithoutDamageOrVfx()
    {
        foreach (var state in new[] { ImpactState.Expired, ImpactState.Result, ImpactState.Exit })
        {
            using var fixture = new PoolFixture();
            var enemy = new EnemyStub(Vector3.zero);
            Assert.That(fixture.Enemies.TryRegister(enemy), Is.True);
            fixture.Resources.Succeed(fixture.Prefab);
            var shot = fixture.Pool.SpawnAsync(Shot, () => (Vector3.zero, Vector3.forward), default);
            yield return WaitFor(() => shot.GetAwaiter().IsCompleted, $"{state}: готовность снаряда");
            Assert.That(shot.GetAwaiter().GetResult(), Is.True);
            var activation = fixture.Pool.ActiveProjectiles.Single();
            var instance = fixture.ActiveInstance();

            switch (state)
            {
                case ImpactState.Expired:
                    yield return WaitFor(() => activation.IsExpired, "снаряд истёк до проверки зарегистрированного контакта");
                    break;
                case ImpactState.Result:
                    fixture.Run.ReportHeroDeath(Time.frameCount);
                    break;
                case ImpactState.Exit:
                    fixture.Run.RequestExit();
                    break;
            }

            using var collisions = fixture.StartCollisions();
            yield return WaitFor(() => fixture.Pool.ActiveProjectiles.Count == 0, $"{state}: возврат снаряда");
            Assert.That(fixture.Pool.TryFinish(activation, null), Is.False, state.ToString());
            Assert.That(instance.gameObject.activeSelf, Is.False, state.ToString());
            Assert.That(enemy.HitCount, Is.Zero, state.ToString());
            Assert.That(fixture.Vfx.Count, Is.Zero, state.ToString());
        }
    }

    [UnityTest]
    public IEnumerator FailedCoreWarmupCanBeRetried()
    {
        using var fixture = new PoolFixture();
        var failed = fixture.Pool.SpawnAsync(Shot, () => (Vector3.zero, Vector3.forward), default);
        var failedLifetime = fixture.Resources.CurrentLifetime;
        const string message = "Проверочный сбой загрузки снаряда";
        LogAssert.Expect(LogType.Exception, new Regex(message));
        fixture.Resources.Fail(new InvalidOperationException(message));
        yield return WaitFor(() => failed.GetAwaiter().IsCompleted, "ошибка первого прогрева");
        Assert.Throws<InvalidOperationException>(() => failed.GetAwaiter().GetResult());
        Assert.That(failedLifetime.IsOngoing, Is.False);
        Assert.That(fixture.Pool.ActiveProjectiles, Is.Empty);

        var retried = fixture.Pool.SpawnAsync(Shot, () => (Vector3.zero, Vector3.forward), default);
        Assert.That(fixture.Resources.CurrentLifetime, Is.Not.SameAs(failedLifetime));
        fixture.Resources.Succeed(fixture.Prefab);
        yield return WaitFor(() => retried.GetAwaiter().IsCompleted, "повторный прогрев Core");
        Assert.That(retried.GetAwaiter().GetResult(), Is.True);
        Assert.That(fixture.Pool.ActiveProjectiles.Count, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator DefendDirectEntryCreatesOneLocalHeroAndIssuesProjectile()
    {
        var scene = SceneManager.GetActiveScene();
        Assert.That(scene.path, Is.EqualTo(DefendPath));
        var context = Object.FindObjectsByType<SceneContext>()
            .Single(item => item.gameObject.scene == scene);
        var holder = context.Container.Resolve<IHeroHolder>();
        yield return WaitFor(() => holder.HeroRx.CurrentValue != null, "локальный герой Defend");

        var hero = holder.HeroRx.CurrentValue;
        Assert.That(hero.Id, Is.EqualTo(Constants.Hero.Id.DefendHero));
        var provider = context.Container.Resolve<IProjectilesProvider>();
        var fabric = context.Container.Resolve<IProjectileFabric>();
        Assert.That(fabric, Is.SameAs(provider));
        var start = hero.WeaponShootPoint.position;
        var fired = fabric.SpawnAsync((RangeAttackModel)hero.HeroAttackModel, () => (start, start + Vector3.forward), default);
        yield return WaitFor(() => fired.GetAwaiter().IsCompleted, "сценический пул Defend");
        Assert.That(fired.GetAwaiter().GetResult(), Is.True);
        Assert.That(provider.TryFinish(provider.ActiveProjectiles.Single(), null), Is.True);
        var heroes = Object.FindObjectsByType<Hero>(FindObjectsInactive.Include)
            .Where(item => item.gameObject.scene == scene);
        Assert.That(heroes.Single(), Is.SameAs(hero));
    }

    private static IEnumerator WaitFor(Func<bool> condition, string step)
    {
        var deadline = Time.realtimeSinceStartupAsDouble + 15d;
        while (!condition())
        {
            Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), step);
            yield return null;
        }
    }

    private enum Trigger { Pause, ChangeTarget, TargetDeath, TargetRespawn, Exit }
    private enum ImpactState { Expired, Result, Exit }

    private sealed class PoolFixture : IDisposable
    {
        public readonly GameObject Prefab = new("Bullet source");
        public readonly GameObject Root = new("Projectile test root");
        public readonly Lifetime Lifetime = new();
        public readonly EventBus Events = new();
        public readonly ControlledResources Resources = new();
        public readonly ObservedCombat State;
        public readonly EnemyProvider Enemies = new();
        public readonly RecordingVfx Vfx = new();
        public readonly BattleRun Run;
        public readonly CombatService Combat;
        public readonly RecordingFabric Fabric;
        public readonly ProjectilesProvider Pool;
        private readonly RectanglesProvider _rectangles;

        public PoolFixture()
        {
            Prefab.AddComponent<Projectile>();
            State = new ObservedCombat(new HeroStub(Root.transform));
            Run = new BattleRun(new SpecSource(), Events);
            Combat = new CombatService(State, Enemies, Run);
            Pool = new ProjectilesProvider(new DiContainer(), Resources, Lifetime, new AssetReference("test"), Root.transform);
            Fabric = new RecordingFabric(Pool);
            _rectangles = new RectanglesProvider(Enemies, State);
        }

        public HeroAttackService StartAttack() => new(State, State, Fabric, Lifetime, Events, Run, Enemies);

        public ProjectilesCollisionSystem StartCollisions() => new(_rectangles, Combat, Vfx, Pool);

        public Projectile ActiveInstance() => Root.GetComponentsInChildren<Projectile>().Single();

        public void Dispose()
        {
            Pool.Dispose();
            _rectangles.Dispose();
            Run.Dispose();
            Events.Dispose();
            Lifetime.Dispose();
            State.Dispose();
            Object.Destroy(Root);
            Object.Destroy(Prefab);
        }
    }

    private sealed class SpecSource : ILevelRunSpecSource
    {
        public LevelRunSpec TakeSpec() => new("projectile-test", 120);
    }

    private sealed class ObservedCombat : IHeroHolder, IPlayerTargetObserver, IDisposable
    {
        private readonly ReactiveProperty<IHero> _hero;
        private readonly ReactiveProperty<IEnemy> _target = new();

        public ObservedCombat(IHero hero) => _hero = new ReactiveProperty<IHero>(hero);

        ReadOnlyReactiveProperty<IHero> IHeroHolder.HeroRx => _hero;
        ReadOnlyReactiveProperty<IEnemy> IPlayerTargetObserver.TargetRx => _target;

        public void HeroDie() => _hero.Value = null;
        public void SetTarget(IEnemy target) => _target.Value = target;

        public void Dispose()
        {
            _hero.Dispose();
            _target.Dispose();
        }
    }

    private sealed class RecordingFabric : IProjectileFabric
    {
        private readonly IProjectileFabric _inner;
        public List<Request> Requests { get; } = new();

        public RecordingFabric(IProjectileFabric inner) => _inner = inner;

        public async UniTask<bool> SpawnAsync(
            RangeAttackModel model,
            Func<(Vector3 Start, Vector3 End)?> getShot,
            CancellationToken token)
        {
            var request = new Request { Token = token };
            Requests.Add(request);
            try
            {
                request.Fired = await _inner.SpawnAsync(model, getShot, token);
                return request.Fired;
            }
            finally
            {
                request.Completed = true;
            }
        }

        public sealed class Request
        {
            public CancellationToken Token;
            public bool Fired;
            public bool Completed;
        }
    }

    private sealed class ControlledResources : IResourceLoadService
    {
        private UniTaskCompletionSource<GameObject> _source;
        public ILifetime CurrentLifetime { get; private set; }

        public void Succeed(GameObject value) => _source.TrySetResult(value);
        public void Fail(Exception error) => _source.TrySetException(error);

        public async UniTask<T> LoadAsync<T>(AssetReference assetReference, ILifetime lifetime)
        {
            CurrentLifetime = lifetime;
            _source = new UniTaskCompletionSource<GameObject>();
            return (T)(object)await _source.Task;
        }

        public UniTask<T> LoadAsync<T>(string key, ILifetime lifetime) => throw new NotSupportedException();
        public UniTask<T> LoadWithComponentAsync<T>(AssetReference reference, ILifetime lifetime) where T : Component => throw new NotSupportedException();
        public UniTask<T> LoadWithComponentAsync<T>(string key, ILifetime lifetime) where T : Component => throw new NotSupportedException();
        public UniTask<T> LoadAndReleaseAsync<T>(string key) => throw new NotSupportedException();
        public UniTask<T> LoadAndReleaseAsync<T>(AssetReference reference) => throw new NotSupportedException();
    }

    private sealed class HeroStub : IHero
    {
        public HeroStub(Transform transform) => Transform = transform;
        public string Id => "hero";
        public float Speed => 0f;
        public float Health => 100f;
        public bool IsDead => false;
        public Vector3 Position => Transform.position;
        public Transform Transform { get; }
        public Transform WeaponShootPoint => Transform;
        public IHeroModel Model => null;
        public IAttackModel HeroAttackModel => Shot;
        public event Action LethalDamageTaken { add { } remove { } }
        public void Initialize(IHeroModel model, IAttackModel attackModel) => throw new NotSupportedException();
        public void Move(Vector3 direction) => throw new NotSupportedException();
        public void Rotate(Vector3 direction) => throw new NotSupportedException();
        public void TakeDamage(float damage) => throw new NotSupportedException();
        public void Heal(float amount) => throw new NotSupportedException();
        public UniTask Die() => throw new NotSupportedException();
        public UniTask AttackPrepare() => UniTask.CompletedTask;
        public UniTask Attack() => UniTask.WaitUntilCanceled(Transform.GetCancellationTokenOnDestroy());
    }

    private sealed class EnemyStub : IEnemy
    {
        public EnemyStub(Vector3 position) => Position = position;
        public string Id => "enemy";
        public Vector3 Position { get; }
        public float Health { get; private set; } = 100f;
        public int HitCount { get; private set; }
        public Action Damaged;
        public bool IsDead { get; private set; }
        public bool IsAttack => false;
        public bool Active => !IsDead;
        public IEnemyModel Model => null;
        public IAttackModel EnemyAttackModel => null;
        public void Initialize(IEnemyModel model, IAttackModel attackModel) => throw new NotSupportedException();
        public void ReInitialize()
        {
            IsDead = false;
            Health = 100f;
        }
        public void Move(Vector3 offset) => throw new NotSupportedException();
        public void MoveTo(Vector3 position) => throw new NotSupportedException();
        public void Rotate(Vector3 direction) => throw new NotSupportedException();
        public void Heal(float amount) => throw new NotSupportedException();
        public UniTask AttackPrepare() => throw new NotSupportedException();
        public UniTask Attack() => throw new NotSupportedException();

        public void TakeDamage(float damage)
        {
            Health -= damage;
            HitCount++;
            Damaged?.Invoke();
        }

        public UniTask Die()
        {
            IsDead = true;
            return UniTask.CompletedTask;
        }
    }

    private sealed class RecordingVfx : IVfxService
    {
        public int Count { get; private set; }
        public string Id { get; private set; }
        public Vector3 Position { get; private set; }

        public async UniTaskVoid ShowVfx(string id, Vector3 position)
        {
            Count++;
            Id = id;
            Position = position;
            await UniTask.CompletedTask;
        }
    }
}
#endif
