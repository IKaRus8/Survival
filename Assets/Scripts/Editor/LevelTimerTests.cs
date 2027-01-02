using System.Collections.Generic;
using Core.Events;
using Core.ResourceLoader;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Features.Battle.Services;
using Features.Levels.Data.Models;
using Features.Levels.Interfaces;
using Logic.Interfaces.Services.Level;
using Logic.Services.Level;
using NUnit.Framework;
using UI.Interfaces.View;
using UnityEngine;
using Zenject;

public sealed class LevelTimerTests
{
    [Test]
    public void TimerKeepsFractionalRemainderAcrossTwoPausesAndSignalsZeroOnce()
    {
        var run = new RecordingRun();
        var view = new RecordingView();
        var time = 0d;
        using var timer = new LevelTimer(view, run, () => time);
        var tickable = (ITickable)timer;
        Assert.That(view.Values, Is.EqualTo(new[] { 120 }));

        time = 2.5;
        timer.Resume();
        timer.Pause();
        time = 102.5;
        timer.Pause();
        tickable.Tick();
        Assert.That(timer.RemainingSeconds, Is.EqualTo(117.5));
        Assert.That(view.Values, Is.EqualTo(new[] { 120, 118 }));

        timer.Resume();
        time = 219.75;
        timer.Resume();
        timer.Pause();
        Assert.That(timer.RemainingSeconds, Is.EqualTo(0.25));
        Assert.That(view.Values, Is.EqualTo(new[] { 120, 118, 1 }));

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
        Assert.That(view.Values, Is.EqualTo(new[] { 120, 118, 1, 0 }));
        Assert.That(run.ExpiryFrames, Is.EqualTo(new[] { Time.frameCount }));
    }

    [Test]
    public void DisposedTimerIgnoresLateTickAndResume()
    {
        var run = new RecordingRun();
        var view = new RecordingView();
        var time = 0d;
        using var timer = new LevelTimer(view, run, () => time);
        timer.Pause();

        timer.Dispose();
        timer.Dispose();
        timer.Resume();
        time = 120;
        ((ITickable)timer).Tick();

        Assert.That(view.Values, Is.EqualTo(new[] { 120 }));
        Assert.That(run.ExpiryFrames, Is.Empty);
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
        public List<int> Values { get; } = new();
        public void Show(int secondsRemaining) => Values.Add(secondsRemaining);
    }

    private sealed class RecordingPauseHandler : IPauseHandler
    {
        public int Pauses { get; private set; }
        public int Resumes { get; private set; }
        public void Pause() => Pauses++;
        public void Resume() => Resumes++;
    }
}
