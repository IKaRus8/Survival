#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.Threading;
using System.Text.RegularExpressions;
using Core.Events;
using Core.ResourceLoader;
using Core.ScreenManager.Interfaces;
using Cysharp.Threading.Tasks;
using Features.Battle.Data.Models;
using Features.Battle.Services;
using Features.Levels.Data.Models;
using Features.Levels.Interfaces;
using Logic.Interfaces.Presenters;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Presenters;
using Logic.Services.Level;
using NUnit.Framework;
using R3;
using UI.Interfaces.Popups;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Zenject;

public sealed class SurvivalWindowTests
{
    [Test]
    public void SettingsLoadFailurePreventsFurtherRequests()
    {
        using var lifetime = new Lifetime();
        var pause = new TestPause();
        var menu = new TestMenu();
        var screens = new TestScreens { Load = (_, _) =>
            UniTask.FromException<IBaseScreen>(new InvalidOperationException("Settings load failed.")) };
        using var settings = new SettingsPopupPresenter(pause, screens, lifetime, new LevelMenuExit(menu, null), null);

        LogAssert.Expect(LogType.Exception, new Regex("Settings load failed"));
        settings.Open(new OpenSettings()).GetAwaiter().GetResult();
        Assert.That(menu.Requests, Is.EqualTo(1));
        menu.Completion.TrySetResult();
        screens.Load = (_, _) => UniTask.FromResult<IBaseScreen>(new TestScreen());
        settings.Open(new OpenSettings()).GetAwaiter().GetResult();

        Assert.That(screens.Requests, Is.EqualTo(new[] { "SettingsPopup" }));
        Assert.That(menu.Requests, Is.EqualTo(1));
        Assert.That(screens.InputBlocks, Is.Zero);
        Assert.That(pause.Pauses, Is.EqualTo(1));
        Assert.That(pause.Resumes, Is.Zero);
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void SettingsSystemCloseDoesNotResumeAndExplicitResumeAllowsReopening()
    {
        using var lifetime = new Lifetime();
        var pause = new TestPause();
        var waiting = new UniTaskCompletionSource<IBaseScreen>();
        var screens = new TestScreens { Load = (_, token) => waiting.Task.AttachExternalCancellation(token) };
        var menu = new TestMenu();
        using var settings = new SettingsPopupPresenter(pause, screens, lifetime, new LevelMenuExit(menu, null), null);
        var firstShow = settings.Open(new OpenSettings());
        settings.Open(new OpenSettings()).GetAwaiter().GetResult();
        Assert.That(screens.Requests, Is.EqualTo(new[] { "SettingsPopup" }));
        Assert.That(pause.Pauses, Is.EqualTo(1));
        var popup = new TestScreen();
        waiting.TrySetResult(popup);
        firstShow.GetAwaiter().GetResult();
        settings.Open(new OpenSettings()).GetAwaiter().GetResult();
        var lateClose = popup.Closed;
        var lateResume = popup.Resume;
        var lateMenu = popup.Menu;
        popup.Close();
        Assert.That(popup.Closed, Is.Null);
        Assert.That(popup.Resume, Is.Null);
        Assert.That(popup.Menu, Is.Null);

        settings.Open(new OpenSettings()).GetAwaiter().GetResult();
        lateClose();
        lateResume(new ResumeBattle());
        lateMenu(new BackToMenu());
        Assert.That(pause.Resumes, Is.Zero);
        Assert.That(menu.Requests, Is.Zero);
        var resume = popup.Resume;
        resume(new ResumeBattle());
        resume(new ResumeBattle());
        Assert.That(popup.Closes, Is.EqualTo(2));
        Assert.That(pause.Resumes, Is.EqualTo(1));

        settings.Open(new OpenSettings()).GetAwaiter().GetResult();
        Assert.That(pause.Pauses, Is.EqualTo(2));
        resume(new ResumeBattle());
        Assert.That(pause.Resumes, Is.EqualTo(1));
        popup.Resume(new ResumeBattle());
        Assert.That(pause.Resumes, Is.EqualTo(2));
    }

    [Test]
    public void VictoryCancelsPendingSettingsWithoutResumingAndShowsCommittedResult()
    {
        using var lifetime = new Lifetime();
        using var events = new EventBus();
        using var run = new BattleRun(new RunSpecSource(), events);
        var pause = new TestPause();
        var waiting = new UniTaskCompletionSource<IBaseScreen>();
        var resultWindow = new TestScreen();
        var screens = new TestScreens { Load = (key, token) =>
            key == "SettingsPopup" ? waiting.Task.AttachExternalCancellation(token) : UniTask.FromResult<IBaseScreen>(resultWindow) };
        var menu = new LevelMenuExit(new TestMenu(), run);
        using var settings = new SettingsPopupPresenter(pause, screens, lifetime, menu, run);
        using var result = new GameEndedPopupPresenter(screens, pause, menu, settings, events, lifetime, run);
        result.Initialize();

        var opening = settings.Open(new OpenSettings());
        run.ReportTimeExpired(1);
        run.AdvanceFrame(2);
        opening.GetAwaiter().GetResult();
        waiting.TrySetResult(new TestScreen());
        settings.Open(new OpenSettings()).GetAwaiter().GetResult();

        Assert.That(screens.Requests, Is.EqualTo(new[] { "SettingsPopup", "GameEndedPopup" }));
        Assert.That(screens.InputBlocks, Is.Zero);
        Assert.That(resultWindow.Result, Is.SameAs(run.Result));
        Assert.That(pause.Resumes, Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MenuButtonKeepsItsWindowAndCanRetryAfterSceneLoadFailure(bool showResult)
    {
        using var lifetime = new Lifetime();
        using var events = new EventBus();
        using var run = new BattleRun(new RunSpecSource(), events);
        var menu = new TestMenu();
        var exit = new LevelMenuExit(menu, run);
        var pause = new TestPause();
        var window = new TestScreen();
        var screens = new TestScreens { Load = (_, _) => UniTask.FromResult<IBaseScreen>(window) };
        using var settings = new SettingsPopupPresenter(pause, screens, lifetime, exit, run);
        using var result = new GameEndedPopupPresenter(screens, pause, exit, settings, events, lifetime, run);
        result.Initialize();
        if (showResult)
        {
            run.ReportTimeExpired(1);
            run.AdvanceFrame(2);
        }
        else
        {
            settings.Open(new OpenSettings()).GetAwaiter().GetResult();
        }

        window.Menu(new BackToMenu());
        window.Menu(new BackToMenu());
        Assert.That(menu.Requests, Is.EqualTo(1));
        var committed = run.Result;

        LogAssert.Expect(LogType.Exception, new Regex("Menu load failed"));
        menu.Completion.TrySetException(new InvalidOperationException("Menu load failed."));
        Assert.That(window.Closes, Is.Zero);
        window.Resume?.Invoke(new ResumeBattle());
        Assert.That(pause.Resumes, Is.Zero);
        window.Menu(new BackToMenu());
        menu.Completion.TrySetResult();
        Assert.That(menu.Requests, Is.EqualTo(2));
        Assert.That(run.Result, Is.SameAs(committed));
        Assert.That(committed.Outcome, Is.EqualTo(showResult ? BattleOutcome.Victory : BattleOutcome.Quit));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ResultReleasesItsCommandsOnCloseOrSceneDisposal(bool unload)
    {
        using var lifetime = new Lifetime();
        using var events = new EventBus();
        var pause = new TestPause();
        var menu = new TestMenu();
        var exit = new LevelMenuExit(menu, null);
        var popup = new TestScreen();
        var screens = new TestScreens { Load = (_, _) => UniTask.FromResult<IBaseScreen>(popup) };
        using var settings = new SettingsPopupPresenter(pause, screens, lifetime, exit, null);
        using var presenter = new GameEndedPopupPresenter(screens, pause, exit, settings, events, lifetime, null);

        presenter.ShowPopup().GetAwaiter().GetResult();
        Assert.That(popup.Result, Is.Null);
        var lateMenu = popup.Menu;
        if (unload)
            presenter.Dispose();
        else
            popup.Close();
        lateMenu(new BackToMenu());

        Assert.That(menu.Requests, Is.Zero);
        Assert.That(popup.Closes, Is.EqualTo(1));
        Assert.That(popup.Closed, Is.Null);
        Assert.That(popup.Menu, Is.Null);
    }

    [Test]
    public void ResultThatFinishesLoadingAfterSceneDisposalIsClosedWithoutBinding()
    {
        using var lifetime = new Lifetime();
        using var events = new EventBus();
        using var run = new BattleRun(new RunSpecSource(), events);
        var pause = new TestPause();
        var exit = new LevelMenuExit(new TestMenu(), run);
        var latePopup = new TestScreen();
        var waiting = new UniTaskCompletionSource<IBaseScreen>();
        var screens = new TestScreens { Load = (_, _) => waiting.Task };
        using var settings = new SettingsPopupPresenter(pause, screens, lifetime, exit, run);
        using var presenter = new GameEndedPopupPresenter(screens, pause, exit, settings, events, lifetime, run);
        presenter.Initialize();

        run.ReportTimeExpired(1);
        run.AdvanceFrame(2);
        Assert.That(screens.Requests, Is.EqualTo(new[] { "GameEndedPopup" }));
        presenter.Dispose();
        waiting.TrySetResult(latePopup);

        Assert.That(latePopup.Closes, Is.EqualTo(1));
        Assert.That(latePopup.Result, Is.Null);
        Assert.That(latePopup.Closed, Is.Null);
        Assert.That(latePopup.Menu, Is.Null);
    }

    private sealed class RunSpecSource : ILevelRunSpecSource
    {
        public LevelRunSpec TakeSpec() => new("SurvivalLevelScene", 120);
    }

    private sealed class TestPause : IPauseService
    {
        public int Pauses { get; private set; }
        public int Resumes { get; private set; }
        public void Pause() => Pauses++;
        public void Resume() => Resumes++;
    }

    private sealed class TestMenu : ISceneLoader
    {
        public UniTaskCompletionSource Completion { get; private set; }
        public int Requests { get; private set; }

        public UniTask LoadMenuSceneAsync()
        {
            Requests++;
            Completion = new UniTaskCompletionSource();
            return Completion.Task;
        }

        public UniTask LoadSceneAsync(string sceneName) => throw new NotSupportedException();
        public UniTask LoadSurvivalLevelSceneAsync() => throw new NotSupportedException();
        public UniTask LoadDefendLevelSceneAsync() => throw new NotSupportedException();
    }

    private sealed class TestScreen : ISettingsPopup, IGameEndedPopup
    {
        public Action Closed { get; private set; }
        public BattleResult Result { get; private set; }
        public Action<ResumeBattle> Resume { get; private set; }
        public Action<BackToMenu> Menu { get; private set; }
        public int Closes { get; private set; }

        public IDisposable Bind(Action<ResumeBattle> resume, Action<BackToMenu> menu)
        {
            Resume = resume;
            Menu = menu;
            return Disposable.Create(() =>
            {
                Resume = null;
                Menu = null;
            });
        }

        public IDisposable Bind(ShowBattleResult command, Action<BackToMenu> menu)
        {
            Result = command.Result;
            Menu = menu;
            return Disposable.Create(() => Menu = null);
        }

        public IDisposable SubscribeClose(Action handler)
        {
            Closed += handler;
            return Disposable.Create(() => Closed -= handler);
        }

        public void Close()
        {
            Closes++;
            Closed?.Invoke();
        }
    }

    private sealed class TestScreens : IScreenManager
    {
        public Func<string, CancellationToken, UniTask<IBaseScreen>> Load { get; set; }
        public List<string> Requests { get; } = new();
        public int InputBlocks { get; private set; }

        public async UniTask<T> ShowAsync<T>(ScreenDefinition<T> definition, CancellationToken token = default,
            IInstantiator instantiator = null) where T : IBaseScreen
        {
            Requests.Add(definition.Id);
            return (T)await Load(definition.Id, token);
        }

        public IDisposable AcquireInputBlock()
        {
            InputBlocks++;
            return Disposable.Create(() => InputBlocks--);
        }

        public void Enqueue<T>(ScreenDefinition<T> definition, Action<T> onShown = null) where T : IBaseScreen =>
            throw new NotSupportedException();
        public bool Back() => throw new NotSupportedException();
        public void CloseAll() => throw new NotSupportedException();
        public IReadOnlyList<ScreenSnapshot> GetSnapshot() => throw new NotSupportedException();
        public IDisposable RegisterSceneInputRoot(VisualElement root) => throw new NotSupportedException();
    }
}
#endif
