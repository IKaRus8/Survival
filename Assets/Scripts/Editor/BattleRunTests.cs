using System;
using System.Collections.Generic;
using Core.Events;
using Core.ResourceLoader;
using Cysharp.Threading.Tasks;
using Data.Models;
using Data.Models.Attack;
using Features.Battle.Data.Models;
using Features.Battle.Services;
using Features.Levels.Data.Models;
using Features.Levels.Interfaces;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity.Player;
using Logic.RuntimeData;
using Logic.Services.Level;
using Logic.Services.Level.Survival.Hero;
using Logic.Unity.Player;
using NUnit.Framework;
using R3;
using UI.Interfaces.View;
using UnityEngine;

public class BattleRunTests
{
    [Test]
    public void TimeExpiryCommitsVictoryAfterTheExpiryFrameOnly()
    {
        using var events = new EventBus();
        using var lifetime = new Lifetime();
        using var run = CreateRun(events);
        var facts = new List<BattleResult>();
        events.Subscribe<BattleResult>(facts.Add, lifetime);

        run.ReportTimeExpired(10);
        run.AdvanceFrame(10);

        Assert.That(run.Phase, Is.EqualTo(BattlePhase.Active));
        Assert.That(run.Result, Is.Null);
        Assert.That(facts, Is.Empty);

        run.ReportTimeExpired(11);
        run.AdvanceFrame(11);

        Assert.That(run.Phase, Is.EqualTo(BattlePhase.Finished));
        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
        Assert.That(run.Result.RunId, Is.EqualTo(run.Spec.RunId));
        Assert.That(facts, Is.EqualTo(new[] { run.Result }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void DeathAndExpiryInEitherOrderInOneFrameCommitOneDefeat(bool deathFirst)
    {
        using var events = new EventBus();
        using var lifetime = new Lifetime();
        using var run = CreateRun(events);
        var facts = new List<BattleResult>();
        events.Subscribe<BattleResult>(facts.Add, lifetime);

        if (deathFirst)
        {
            run.ReportHeroDeath(10);
            run.ReportTimeExpired(10);
        }
        else
        {
            run.ReportTimeExpired(10);
            run.AdvanceFrame(10);
            run.ReportHeroDeath(10);
        }

        run.AdvanceFrame(11);
        run.ReportHeroDeath(11);

        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Defeat));
        Assert.That(facts, Is.EqualTo(new[] { run.Result }));
    }

    [Test]
    public void DeathBeforeTimeExpiryCommitsDefeatImmediately()
    {
        using var events = new EventBus();
        using var run = CreateRun(events);

        run.ReportHeroDeath(9);

        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Defeat));
        run.ReportTimeExpired(10);
        run.AdvanceFrame(11);
        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Defeat));
    }

    [Test]
    public void DeathBeforeFirstTickOfNextFrameKeepsVictory()
    {
        using var events = new EventBus();
        using var run = CreateRun(events);

        run.ReportTimeExpired(10);
        run.ReportHeroDeath(11);

        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
    }

    [Test]
    public void ResultIsCommittedBeforeSynchronousSubscriberCanReenter()
    {
        using var events = new EventBus();
        using var lifetime = new Lifetime();
        using var run = CreateRun(events);
        var calls = 0;
        events.Subscribe<BattleResult>(result =>
        {
            calls++;
            Assert.That(run.Phase, Is.EqualTo(BattlePhase.Finished));
            Assert.That(run.Result, Is.SameAs(result));
            run.ReportHeroDeath(11);
            run.ReportTimeExpired(11);
            run.RequestExit();
        }, lifetime);

        run.ReportTimeExpired(10);
        run.AdvanceFrame(11);

        Assert.That(calls, Is.EqualTo(1));
        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
        Assert.That(run.IsLeaving, Is.True);
    }

    [Test]
    public void ExitingAnActiveRunCommitsQuitAndRejectsLateSignals()
    {
        using var events = new EventBus();
        using var lifetime = new Lifetime();
        using var run = CreateRun(events);
        var facts = new List<BattleResult>();
        events.Subscribe<BattleResult>(facts.Add, lifetime);

        run.ReportTimeExpired(10);
        run.RequestExit();
        run.RequestExit();
        run.ReportHeroDeath(10);
        run.AdvanceFrame(11);

        Assert.That(run.IsLeaving, Is.True);
        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Quit));
        Assert.That(facts, Is.EqualTo(new[] { run.Result }));
    }

    [Test]
    public void MenuLoadsWithoutASurvivalRun()
    {
        var sceneLoader = new TestSceneLoader();
        var menuExit = new LevelMenuExit(sceneLoader, null);

        var load = menuExit.LoadMenuAsync();
        sceneLoader.Complete();
        load.GetAwaiter().GetResult();

        Assert.That(sceneLoader.Keys, Is.EqualTo(new[] { "MenuScene" }));
    }

    [Test]
    public void DisposingAnActiveRunRecordsQuitWithoutPublishing()
    {
        using var events = new EventBus();
        using var lifetime = new Lifetime();
        using var run = CreateRun(events);
        var facts = new List<BattleResult>();
        events.Subscribe<BattleResult>(facts.Add, lifetime);

        run.Dispose();
        run.RequestExit();
        run.ReportHeroDeath(10);

        Assert.That(run.IsLeaving, Is.True);
        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Quit));
        Assert.That(facts, Is.Empty);
    }

    [Test]
    public void DisposingLevelTimerUnsubscribesAndRemovesOnlyItsTimer()
    {
        using var events = new EventBus();
        using var run = CreateRun(events);
        var timers = new TestTimerService();
        var otherTimer = timers.StartTimer("other", TimeSpan.FromMinutes(1));
        var timer = new LevelTimer(timers, new TestTimerView(), run);

        Assert.That(timer.Timer.Duration, Is.EqualTo(TimeSpan.FromSeconds(run.Spec.DurationSeconds)));

        timer.Dispose();
        timer.Dispose();
        timer.Timer.SubtractDuration(TimeSpan.FromMinutes(3));
        timer.Timer.Tick();
        run.AdvanceFrame(Time.frameCount + 1);

        Assert.That(run.Result, Is.Null);
        Assert.That(timers.ActiveTimers, Is.EqualTo(new[] { otherTimer }));
    }

    [Test]
    public void LoaderHandsOffOneSpecAndRejectsConcurrentLoadsUntilSceneCompletes()
    {
        var sceneLoader = new TestSceneLoader();
        var loader = new LevelLoader(sceneLoader);
        var firstLoad = loader.LoadLevel();
        loader.LoadLevel().GetAwaiter().GetResult();

        using var events = new EventBus();
        using var firstRun = new BattleRun(loader, events);
        Assert.Throws<InvalidOperationException>(() => loader.TakeSpec());
        loader.LoadLevel().GetAwaiter().GetResult();

        Assert.That(sceneLoader.Keys, Is.EqualTo(new[] { "SurvivalLevelScene" }));
        Assert.That(firstRun.Spec.LevelKey, Is.EqualTo("SurvivalLevelScene"));
        Assert.That(firstRun.Spec.DurationSeconds, Is.EqualTo(120));
        sceneLoader.Complete();
        firstLoad.GetAwaiter().GetResult();
        Assert.Throws<InvalidOperationException>(() => loader.TakeSpec());

        var nextLoad = loader.LoadLevel();
        using var secondRun = new BattleRun(loader, events);
        sceneLoader.Complete();
        nextLoad.GetAwaiter().GetResult();

        firstRun.RequestExit();
        firstRun.Dispose();
        firstRun.ReportHeroDeath(10);
        Assert.That(firstRun.Result.RunId, Is.EqualTo(firstRun.Spec.RunId));
        Assert.That(firstRun.Result.Outcome, Is.EqualTo(BattleOutcome.Quit));
        Assert.That(secondRun.Spec.RunId, Is.Not.EqualTo(firstRun.Spec.RunId));
        Assert.That(secondRun.Result, Is.Null);
    }

    [Test]
    public void LoaderClearsUnclaimedSpecOnFailureAndAllowsRetry()
    {
        var sceneLoader = new TestSceneLoader();
        var loader = new LevelLoader(sceneLoader);
        var failedLoad = loader.LoadLevel();

        sceneLoader.Fail();
        Assert.Throws<InvalidOperationException>(() => failedLoad.GetAwaiter().GetResult());
        Assert.Throws<InvalidOperationException>(() => loader.TakeSpec());

        var nextLoad = loader.LoadLevel();
        using var events = new EventBus();
        using var nextRun = new BattleRun(loader, events);
        sceneLoader.Complete();
        nextLoad.GetAwaiter().GetResult();

        Assert.That(sceneLoader.Keys.Count, Is.EqualTo(2));
        Assert.That(nextRun.Phase, Is.EqualTo(BattlePhase.Active));
    }

    [Test]
    public void LoaderClearsUnclaimedSpecOnSuccess()
    {
        var sceneLoader = new TestSceneLoader();
        var loader = new LevelLoader(sceneLoader);
        var load = loader.LoadLevel();

        sceneLoader.Complete();
        load.GetAwaiter().GetResult();

        Assert.Throws<InvalidOperationException>(() => loader.TakeSpec());
    }

    [Test]
    public void TakeDamageReportsFirstLethalCrossingSynchronouslyEvenAfterHealing()
    {
        var heroObject = new GameObject("Hero test");
        try
        {
            IHero hero = CreateHero(heroObject);
            var healthAtNotification = new List<float>();
            hero.LethalDamageTaken += () => healthAtNotification.Add(hero.Health);

            hero.TakeDamage(5);
            Assert.That(healthAtNotification, Is.Empty);

            hero.TakeDamage(5);
            Assert.That(healthAtNotification, Is.EqualTo(new[] { 0f }));

            hero.TakeDamage(1);
            hero.Heal(6);
            Assert.That(hero.Health, Is.GreaterThan(0f));
            hero.TakeDamage(6);

            Assert.That(healthAtNotification, Is.EqualTo(new[] { 0f }));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(heroObject);
        }
    }

    [Test]
    public void SurvivalObserverDetachesFromReplacedHeroAndOnDispose()
    {
        var firstHeroObject = new GameObject("First hero test");
        var secondHeroObject = new GameObject("Second hero test");
        try
        {
            using var events = new EventBus();
            using var run = CreateRun(events);
            using var holder = new TestHeroHolder();
            IHero firstHero = CreateHero(firstHeroObject);
            IHero secondHero = CreateHero(secondHeroObject);

            holder.HeroRx.Value = firstHero;
            using (var observer = new SurvivalLevelHeroDeathObserver(holder, run))
            {
                holder.HeroRx.Value = secondHero;
                firstHero.TakeDamage(10);
                Assert.That(run.Result, Is.Null);
            }

            secondHero.TakeDamage(10);
            Assert.That(run.Result, Is.Null);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(firstHeroObject);
            UnityEngine.Object.DestroyImmediate(secondHeroObject);
        }
    }

    private static BattleRun CreateRun(EventBus events)
    {
        return new BattleRun(new TestSpecSource(), events);
    }

    private static IHero CreateHero(GameObject heroObject)
    {
        var hero = heroObject.AddComponent<Hero>();
        hero.Initialize(new HeroModel("hero", 10, 1, "attack"), new MeleeAttackModel("attack", 1, 1, 1));
        return hero;
    }

    private sealed class TestSpecSource : ILevelRunSpecSource
    {
        public LevelRunSpec TakeSpec() => new("SurvivalLevelScene", 120);
    }

    private sealed class TestSceneLoader : ISceneLoader
    {
        private UniTaskCompletionSource _completion;
        public List<string> Keys { get; } = new();

        public UniTask LoadSceneAsync(string sceneName)
        {
            Keys.Add(sceneName);
            _completion = new UniTaskCompletionSource();
            return _completion.Task;
        }

        public void Complete() => _completion.TrySetResult();
        public void Fail() => _completion.TrySetException(new InvalidOperationException("Scene load failed."));
        public UniTask LoadMenuSceneAsync() => LoadSceneAsync("MenuScene");
        public UniTask LoadSurvivalLevelSceneAsync() => throw new NotSupportedException();
        public UniTask LoadDefendLevelSceneAsync() => throw new NotSupportedException();
    }

    private sealed class TestTimerService : ITimerService
    {
        public List<TimerData> ActiveTimers { get; } = new();

        public TimerData StartTimer(string id, TimeSpan duration)
        {
            var timer = new TimerData(id, duration);
            ActiveTimers.Add(timer);
            return timer;
        }

        public TimerData GetTimer(string id) => throw new NotSupportedException();
        public void RemoveTimer(TimerData timer) => ActiveTimers.Remove(timer);
    }

    private sealed class TestTimerView : ILevelTimerView
    {
        public void Show(TimerData timerData)
        {
        }
    }

    private sealed class TestHeroHolder : IHeroHolder, IDisposable
    {
        public ReactiveProperty<IHero> HeroRx { get; } = new();
        public void HeroDie() => HeroRx.Value = null;
        public void Dispose() => HeroRx.Dispose();
    }
}
