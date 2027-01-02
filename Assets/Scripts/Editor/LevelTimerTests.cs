using System.Collections.Generic;
using Core.Events;
using Core.ResourceLoader;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Features.Battle.Services;
using Features.Levels.Data.Models;
using Features.Levels.Interfaces;
using Logic.Interfaces.Presenters;
using Logic.Interfaces.Services.Level;
using Logic.Presenters;
using Logic.Services.Level;
using NUnit.Framework;
using R3;
using UI.Interfaces.View;
using UnityEngine;
using Zenject;

public sealed class LevelTimerTests
{
    [Test]
    public void TimerKeepsFractionalRemainderAcrossTwoPausesAndSignalsZeroOnce()
    {
        var run = new RecordingRun();
        var time = 0d;
        using var timer = new LevelTimer(run, () => time);
        var values = new List<int>();
        var expiryCountAtZero = 0;
        using var subscription = timer.RemainingSecondsRx.Subscribe(seconds =>
        {
            values.Add(seconds);
            if (seconds == 0)
                expiryCountAtZero = run.ExpiryFrames.Count;
        });
        var tickable = (ITickable)timer;
        Assert.That(values, Is.EqualTo(new[] { 120 }));

        time = 2.5;
        timer.Resume();
        timer.Pause();
        time = 102.5;
        timer.Pause();
        tickable.Tick();
        Assert.That(timer.RemainingSeconds, Is.EqualTo(117.5));
        Assert.That(values, Is.EqualTo(new[] { 120, 118 }));

        timer.Resume();
        time = 219.75;
        timer.Resume();
        timer.Pause();
        Assert.That(timer.RemainingSeconds, Is.EqualTo(0.25));
        Assert.That(values, Is.EqualTo(new[] { 120, 118, 1 }));

        time = 500;
        tickable.Tick();
        Assert.That(run.ExpiryFrames, Is.Empty);
        Assert.That(timer.RemainingSeconds, Is.EqualTo(0.25));

        timer.Resume();
        time = 500.125;
        tickable.Tick();
        Assert.That(timer.RemainingSeconds, Is.EqualTo(0.125));
        Assert.That(run.ExpiryFrames, Is.Empty);

        time = 500.25;
        tickable.Tick();
        tickable.Tick();
        timer.Pause();
        timer.Resume();
        Assert.That(timer.RemainingSeconds, Is.Zero);
        Assert.That(values, Is.EqualTo(new[] { 120, 118, 1, 0 }));
        Assert.That(run.ExpiryFrames, Is.EqualTo(new[] { Time.frameCount }));
        Assert.That(expiryCountAtZero, Is.EqualTo(1));
    }

    [Test]
    public void DisposedTimerIgnoresLateTickAndResume()
    {
        var run = new RecordingRun();
        var time = 0d;
        using var timer = new LevelTimer(run, () => time);
        var values = new List<int>();
        using var subscription = timer.RemainingSecondsRx.Subscribe(values.Add);
        timer.Pause();

        timer.Dispose();
        timer.Dispose();
        timer.Resume();
        time = 120;
        ((ITickable)timer).Tick();

        Assert.That(values, Is.EqualTo(new[] { 120 }));
        Assert.That(run.ExpiryFrames, Is.Empty);
    }

    [Test]
    public void HudRebindShowsCurrentSnapshotAndOnlyUpdatesCurrentView()
    {
        var run = new RecordingRun();
        var time = 0d;
        using var timer = new LevelTimer(run, () => time);
        var firstView = new RecordingView();
        var secondView = new RecordingView();
        using var presenter = new BattleHudPresenter(timer, run, firstView);
        ((IInitializable)presenter).Initialize();
        Assert.That(firstView.Snapshots.Count, Is.EqualTo(1));
        Assert.That(firstView.Snapshots[0].RunId, Is.EqualTo(run.Spec.RunId));
        Assert.That(firstView.Snapshots[0].RemainingSeconds, Is.EqualTo(120));

        time = 2.5;
        ((ITickable)timer).Tick();
        presenter.Bind(secondView);
        presenter.Bind(secondView);
        Assert.That(secondView.Snapshots.Count, Is.EqualTo(1));
        Assert.That(secondView.Snapshots[0].RunId, Is.EqualTo(run.Spec.RunId));
        Assert.That(secondView.Snapshots[0].RemainingSeconds, Is.EqualTo(118));

        time = 120;
        ((ITickable)timer).Tick();
        Assert.That(firstView.Snapshots.Count, Is.EqualTo(2));
        Assert.That(firstView.Snapshots[1].RemainingSeconds, Is.EqualTo(118));
        Assert.That(secondView.Snapshots.Count, Is.EqualTo(2));
        Assert.That(secondView.Snapshots[0].RemainingSeconds, Is.EqualTo(118));
        Assert.That(secondView.Snapshots[1].RunId, Is.EqualTo(run.Spec.RunId));
        Assert.That(secondView.Snapshots[1].RemainingSeconds, Is.Zero);
    }

    [Test]
    public void DisposedHudReleasesSubscriptionAndIgnoresLateBind()
    {
        var run = new RecordingRun();
        var time = 0d;
        using var timer = new LevelTimer(run, () => time);
        var view = new RecordingView();
        using var presenter = new BattleHudPresenter(timer, run, view);
        ((IInitializable)presenter).Initialize();
        presenter.Dispose();
        presenter.Dispose();

        var lateView = new RecordingView();
        presenter.Bind(lateView);
        time = 2.5;
        ((ITickable)timer).Tick();

        Assert.That(timer.RemainingSecondsRx.CurrentValue, Is.EqualTo(118));
        Assert.That(view.Snapshots.Count, Is.EqualTo(1));
        Assert.That(lateView.Snapshots, Is.Empty);
    }

    [TestCase(BattleOutcome.Quit)]
    [TestCase(BattleOutcome.Defeat)]
    [TestCase(BattleOutcome.Victory)]
    public void PauseServiceInvokesHandlersOncePerTransitionAndNeverResumesAfterOutcome(BattleOutcome outcome)
    {
        using var events = new EventBus();
        using var lifetime = new Lifetime();
        using var run = new BattleRun(new RunSpecSource(), events);
        var handler = new RecordingPauseHandler();
        var pause = new PauseService(new[] { handler }, lifetime, run);

        pause.Resume();
        pause.Pause();
        pause.Pause();
        pause.Resume();
        pause.Resume();
        pause.Pause();

        switch (outcome)
        {
            case BattleOutcome.Quit:
                run.RequestExit();
                break;
            case BattleOutcome.Defeat:
                run.ReportHeroDeath(1);
                break;
            case BattleOutcome.Victory:
                run.ReportTimeExpired(1);
                pause.Resume();
                run.AdvanceFrame(2);
                break;
        }

        pause.Resume();
        Assert.That(handler.Pauses, Is.EqualTo(2));
        Assert.That(handler.Resumes, Is.EqualTo(1));
        Assert.That(run.Result.Outcome, Is.EqualTo(outcome));
    }

    private sealed class RecordingRun : IBattleRun
    {
        public LevelRunSpec Spec { get; } = new("SurvivalLevelScene", 120);
        public BattlePhase Phase => BattlePhase.Active;
        public BattleResult Result => null;
        public bool IsLeaving => false;
        public bool CanPause => true;
        public List<int> ExpiryFrames { get; } = new();

        public void ReportTimeExpired(int frame) => ExpiryFrames.Add(frame);
        public void ReportHeroDeath(int frame) => Assert.Fail("Таймер не сообщает о смерти.");
        public void RequestExit() => Assert.Fail("Таймер не управляет выходом.");
    }

    private sealed class RunSpecSource : ILevelRunSpecSource
    {
        public LevelRunSpec TakeSpec() => new("SurvivalLevelScene", 120);
    }

    private sealed class RecordingView : ILevelTimerView
    {
        public List<BattleHudSnapshot> Snapshots { get; } = new();
        public void Show(BattleHudSnapshot snapshot) => Snapshots.Add(snapshot);
    }

    private sealed class RecordingPauseHandler : IPauseHandler
    {
        public int Pauses { get; private set; }
        public int Resumes { get; private set; }
        public void Pause() => Pauses++;
        public void Resume() => Resumes++;
    }
}
