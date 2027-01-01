using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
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
using Logic.Presenters;
using Logic.RuntimeData;
using Logic.Services.Level;
using Logic.Services.Level.Survival.Hero;
using Logic.Unity.Player;
using NUnit.Framework;
using R3;
using UI.Interfaces.Popups;
using UI.Interfaces.View;
using UnityEngine;
using UnityEngine.TestTools;

public class BattleRunTests
{
    [Test]
    public void TimeExpiryCommitsVictoryAfterTheExpiryFrameOnly()
    {
        using var run = CreateRun();
        var facts = new List<BattleResult>();
        run.BattleFinished += facts.Add;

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
        using var run = CreateRun();
        var facts = new List<BattleResult>();
        run.BattleFinished += facts.Add;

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
        using var run = CreateRun();

        run.ReportHeroDeath(9);

        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Defeat));
        run.ReportTimeExpired(10);
        run.AdvanceFrame(11);
        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Defeat));
    }

    [Test]
    public void DeathBeforeFirstTickOfNextFrameKeepsVictory()
    {
        using var run = CreateRun();

        run.ReportTimeExpired(10);
        run.ReportHeroDeath(11);

        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
    }

    [Test]
    public void ResultIsCommittedBeforeSynchronousSubscriberCanReenter()
    {
        using var run = CreateRun();
        var calls = 0;
        run.BattleFinished += result =>
        {
            calls++;
            Assert.That(run.Phase, Is.EqualTo(BattlePhase.Finished));
            Assert.That(run.Result, Is.SameAs(result));
            run.ReportHeroDeath(11);
            run.ReportTimeExpired(11);
            run.RequestExit();
        };

        run.ReportTimeExpired(10);
        run.AdvanceFrame(11);

        Assert.That(calls, Is.EqualTo(1));
        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Victory));
        Assert.That(run.IsLeaving, Is.True);
    }

    [Test]
    public void ExitingAnActiveRunCommitsQuitAndRejectsLateSignals()
    {
        using var run = CreateRun();
        var facts = new List<BattleResult>();
        run.BattleFinished += facts.Add;

        run.ReportTimeExpired(10);
        run.RequestExit();
        run.RequestExit();
        run.ReportHeroDeath(10);
        run.AdvanceFrame(11);

        Assert.That(run.IsLeaving, Is.True);
        Assert.That(run.Result.Outcome, Is.EqualTo(BattleOutcome.Quit));
        Assert.That(facts, Is.EqualTo(new[] { run.Result }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void PopupsShareOneMenuRequestAndCanRetryAfterFailure(bool resultFirst)
    {
        using var run = CreateRun();
        var sceneLoader = new TestSceneLoader();
        var menuExit = new LevelMenuExit(sceneLoader, run);
        var popups = new TestPopupSystem();
        var pause = new TestPauseService();
        using var settings = new SettingsPopupPresenter(pause, popups, menuExit, run);
        using var result = new GameEndedPopupPresenter(popups, pause, menuExit, run);

        settings.Show().GetAwaiter().GetResult();
        result.Initialize();
        run.ReportTimeExpired(10);
        run.AdvanceFrame(11);
        var committedResult = run.Result;
        var firstButton = resultFirst ? popups.ResultMenu : popups.SettingsMenu;
        var otherButton = resultFirst ? popups.SettingsMenu : popups.ResultMenu;

        firstButton();
        firstButton();
        otherButton();
        Assert.That(sceneLoader.Keys, Is.EqualTo(new[] { "MenuScene" }));

        LogAssert.Expect(LogType.Exception, new Regex("Scene load failed\\."));
        sceneLoader.Fail();
        Assert.That(run.IsLeaving, Is.True);
        Assert.That(run.Result, Is.SameAs(committedResult));
        Assert.That(popups.CanCloseSettings(), Is.False);

        otherButton();
        firstButton();
        sceneLoader.Complete();
        otherButton();

        Assert.That(sceneLoader.Keys, Is.EqualTo(new[] { "MenuScene", "MenuScene" }));
        Assert.That(run.Result, Is.SameAs(committedResult));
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
    public void DisposingLevelTimerUnsubscribesAndRemovesOnlyItsTimer()
    {
        using var run = CreateRun();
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

        using var firstRun = new BattleRun(loader);
        Assert.Throws<InvalidOperationException>(() => loader.TakeSpec());
        loader.LoadLevel().GetAwaiter().GetResult();

        Assert.That(sceneLoader.Keys, Is.EqualTo(new[] { "SurvivalLevelScene" }));
        Assert.That(firstRun.Spec.LevelKey, Is.EqualTo("SurvivalLevelScene"));
        Assert.That(firstRun.Spec.DurationSeconds, Is.EqualTo(120));
        sceneLoader.Complete();
        firstLoad.GetAwaiter().GetResult();
        Assert.Throws<InvalidOperationException>(() => loader.TakeSpec());

        var nextLoad = loader.LoadLevel();
        using var secondRun = new BattleRun(loader);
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
        using var nextRun = new BattleRun(loader);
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
            using var run = CreateRun();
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

    private static BattleRun CreateRun()
    {
        return new BattleRun(new TestSpecSource());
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

    private sealed class TestPopupSystem : IPopupSystem, ISettingsPopup, IGameEndedPopup
    {
        public Action SettingsMenu { get; private set; }
        public Action ResultMenu { get; private set; }
        public Func<bool> CanCloseSettings { get; private set; }
        public event Action OnClose;

        public UniTask<T> ShowPopup<T>(string key, Func<bool> canShow = null)
        {
            return UniTask.FromResult(canShow?.Invoke() != false ? (T)(object)this : default);
        }

        public void Bind(Action resume, Action toMenu, Func<bool> canClose)
        {
            OnClose += resume;
            SettingsMenu = toMenu;
            CanCloseSettings = canClose;
        }

        public void Bind(BattleResult result, Action backToMenu) => ResultMenu = backToMenu;
        public void Show() { }
        public void Close() => OnClose?.Invoke();
    }

    private sealed class TestPauseService : IPauseService
    {
        public void Pause() { }
        public void Resume() { }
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
