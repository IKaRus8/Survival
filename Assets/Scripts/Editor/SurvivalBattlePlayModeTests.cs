#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Core.Events.Interfaces;
using Core.ResourceLoader.Interfaces;
using Core.ScreenManager.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Features.Levels.Data.Models;
using Logic.Interfaces.Presenters;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Providers.Level.Projectiles;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity.Player;
using Logic.Interfaces.Unity.Enemy;
using Logic.RuntimeData;
using Logic.Services.Level;
using NUnit.Framework;
using UI.Buttons;
using UI.Input;
using UI.Popups;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zenject;

public sealed class SurvivalBattlePlayModeTests
{
    private const string StartScenePath = "Assets/Scenes/StartScene.unity";
    private const string RestoreStartSceneKey = "SurvivalBattlePlayModeTests.RestoreStartScene";
    private const string PreviousStartSceneKey = "SurvivalBattlePlayModeTests.PreviousStartScene";
    private const double DeathAnimationSeconds = 2.5;
    private const double SampleWindowSeconds = 0.4;

    [UnitySetUp]
    public IEnumerator EnterFromStartScene()
    {
        Assert.That(EditorApplication.isPlaying, Is.False);
        var start = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartScenePath);
        Assert.That(start, Is.Not.Null, StartScenePath);

        // Переопределение стартовой сцены сохраняет открытые сцены и несохранённые правки в Edit Mode.
        SessionState.SetString(PreviousStartSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
        SessionState.SetBool(RestoreStartSceneKey, true);
        EditorSceneManager.playModeStartScene = start;
        bool reloadDomain = !EditorSettings.enterPlayModeOptionsEnabled ||
                            (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) == 0;
        yield return new EnterPlayMode(reloadDomain);
    }

    [UnityTearDown]
    public IEnumerator RestoreEditor()
    {
        if (!SessionState.GetBool(RestoreStartSceneKey, false))
            yield break;

        var path = SessionState.GetString(PreviousStartSceneKey, "");
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path)
            ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        SessionState.EraseString(PreviousStartSceneKey);
        SessionState.EraseBool(RestoreStartSceneKey);
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StartScene_SurvivalCommitsOneOutcomePerAttempt()
    {
        Assert.That(Application.isPlaying, Is.True);
        var cases = new[]
        {
            (Trigger.Death, BattleOutcome.Defeat),
            (Trigger.Timeout, BattleOutcome.Victory),
            (Trigger.TimeoutThenDeath, BattleOutcome.Defeat),
            (Trigger.DeathThenTimeout, BattleOutcome.Defeat),
            (Trigger.DeathThenLateTimeout, BattleOutcome.Defeat),
            (Trigger.Quit, BattleOutcome.Quit)
        };
        var runIds = new HashSet<Guid>();
        var attempts = new List<Attempt>();
        try
        {
            foreach (var (trigger, expected) in cases)
            {
                TestContext.Progress.WriteLine($"Survival {trigger}: вход в новую попытку из MenuScene");
                yield return WaitUntil($"{trigger}: кнопка Play в MenuScene",
                    () => SceneManager.GetActiveScene().name == Constants.Scenes.MenuScene &&
                          Click(FindActive<PlayButton>()?.GetComponent<Button>()));

                Attempt attempt = null;
                yield return WaitUntil($"{trigger}: загружены Survival и герой", () =>
                {
                    var scene = SceneManager.GetActiveScene();
                    var context = scene.name == Constants.Scenes.SurvivalLevelScene ? FindActive<SceneContext>() : null;
                    var services = context?.Container;
                    var holder = services?.TryResolve<IHeroHolder>();
                    if (holder?.HeroRx.Value == null)
                        return false;

                    attempt = new Attempt(scene, services, holder);
                    attempts.Add(attempt);
                    return true;
                });

                AssertFresh(attempt, runIds);
                if (trigger == Trigger.Timeout)
                {
                    yield return RejectStaleTimer(attempts[0], attempt);
                    for (var cycle = 1; cycle <= 2; cycle++)
                        yield return ResumeFromSettings(attempt, cycle);
                }

                if (trigger is Trigger.Death or Trigger.Timeout)
                {
                    yield return WaitUntil($"{trigger}: открыть Settings перед исходом",
                        () => Click(FindActive<SettingsButton>()?.GetComponent<Button>()));
                    yield return WaitUntil($"{trigger}: окно Settings", () => FindActive<SettingsPopup>() != null);
                }

                if (trigger == Trigger.Quit)
                {
                    yield return WaitUntil("Quit: открыть Settings", () => Click(FindActive<SettingsButton>()?.GetComponent<Button>()));
                    yield return WaitUntil("Quit: нажать Back to menu",
                        () => Click(FindButton(FindActive<SettingsPopup>(), "BackToMenuButton")));
                    yield return WaitUntil("Quit: возврат в MenuScene без окна результата", () =>
                    {
                        Assert.That(ResultPopups(), Is.Empty, "При добровольном выходе появилось окно результата.");
                        return SceneManager.GetActiveScene().name == Constants.Scenes.MenuScene;
                    });
                    AssertFinished(attempt, expected, trigger.ToString());
                }
                else
                {
                    var startedAt = Time.timeAsDouble;
                    TriggerResult(attempt, trigger);
                    if (expected == BattleOutcome.Defeat)
                    {
                        yield return WaitUntil($"{trigger}: исход зафиксирован до завершения анимации", () =>
                        {
                            Assert.That(ResultPopups(), Is.Empty);
                            Assert.That(Time.timeAsDouble - startedAt, Is.LessThan(DeathAnimationSeconds));
                            return attempt.Run.Result != null;
                        });
                        Assert.That(FindActive<SettingsPopup>(), Is.Null, "Поражение закрывает Settings до анимации.");
                        AssertFinished(attempt, expected, trigger.ToString());
                    }

                    if (trigger == Trigger.DeathThenLateTimeout)
                        yield return ExpireDuringDeathAnimation(attempt, startedAt);

                    GameEndedPopup popup = null;
                    yield return WaitUntil($"{trigger}: окно результата", () =>
                    {
                        var popups = ResultPopups();
                        if (popups.Length == 0)
                            return false;

                        var shownAt = Time.timeAsDouble - startedAt;
                        Assert.That(popups, Has.Length.EqualTo(1), trigger.ToString());
                        Assert.That(FindActive<SettingsPopup>(), Is.Null, trigger.ToString());
                        popup = popups[0];
                        Assert.That(popup.gameObject.scene, Is.EqualTo(attempt.Scene));
                        Assert.That(popup.Result, Is.EqualTo(attempt.Run.Result), trigger.ToString());
                        AssertFinished(attempt, expected, trigger.ToString());
                        if (expected == BattleOutcome.Defeat)
                            Assert.That(shownAt, Is.GreaterThanOrEqualTo(DeathAnimationSeconds - 0.01),
                                $"{trigger}: окно результата появилось до завершения анимации смерти.");
                        TestContext.Progress.WriteLine($"Survival {trigger}: {expected}; первое окно через {shownAt:F3} игровых секунд");
                        return true;
                    });
                    yield return ObserveFor($"{trigger}: единственное окно результата", () =>
                    {
                        Assert.That(AssertSinglePopup(attempt.Scene), Is.SameAs(popup));
                        AssertFinished(attempt, expected, trigger.ToString());
                    });

                    yield return WaitUntil($"{trigger}: кнопка Menu в окне результата", () => Click(FindButton(popup, "MenuButton")));
                    yield return WaitUntil($"{trigger}: возврат в MenuScene",
                        () => SceneManager.GetActiveScene().name == Constants.Scenes.MenuScene);
                    AssertFinished(attempt, expected, $"{trigger} после возврата в меню");
                    Assert.That(ResultPopups(), Is.Empty, $"{trigger}: окно результата осталось после смены сцены.");
                }

                Assert.That(attempt.Scene.isLoaded, Is.False, $"{trigger}: предыдущая сцена Survival осталась загружена.");
            }
        }
        finally
        {
            foreach (var attempt in attempts)
                attempt.Dispose();
        }
    }

    [UnityTest]
    public IEnumerator StartScene_CancelsDelayedSettingsOnExitAndShowsSettingsOnNextRun()
    {
        yield return WaitUntil("Загрузка меню из StartScene", () => FindActive<PlayButton>() != null);
        var project = ProjectContext.Instance.Container;
        var resources = new WindowLoads(project.Resolve<IResourceLoadService>(), delaySettings: true);
        project.Rebind<IResourceLoadService>().FromInstance(resources).AsSingle();

        Attempt first = null;
        yield return EnterAttempt(attempt => first = attempt);
        using var firstAttempt = first;
        yield return WaitUntil("Нажать Settings", () => Click(FindActive<SettingsButton>()?.GetComponent<Button>()));
        yield return WaitUntil("Пакет загрузил префаб, показ ещё ожидает", () => resources.IsWaiting);
        Assert.That(FindActive<SettingsPopup>(), Is.Null);
        var duplicate = first.Services.Resolve<ISettingsPopupPresenter>().Show();
        Assert.That(duplicate.Status, Is.EqualTo(UniTaskStatus.Succeeded), "Повторный запрос должен завершиться сразу.");
        duplicate.GetAwaiter().GetResult();
        Assert.That(resources.SettingsRequests, Is.EqualTo(1));

        yield return project.Resolve<ISceneLoader>().LoadMenuSceneAsync().ToCoroutine();
        yield return WaitUntil("Выход выгрузил сцену с ожидающим окном", () => !first.Scene.isLoaded);
        Assert.That(resources.ScreenLifetime.IsOngoing, Is.False, "Core освобождает срок жизни отложенного окна.");
        resources.Release();
        Assert.That(FindActive<SettingsPopup>(), Is.Null);
        Assert.That(ResultPopups(), Is.Empty);

        Attempt second = null;
        yield return EnterAttempt(attempt => second = attempt);
        using var secondAttempt = second;
        Assert.That(second.Run.Spec.RunId, Is.Not.EqualTo(first.Run.Spec.RunId));
        Assert.That(FindActive<SettingsPopup>(), Is.Null, "Старая загрузка не влияет на новую попытку.");
        yield return ResumeFromSettings(second, 1);
        Assert.That(resources.SettingsRequests, Is.EqualTo(2));
    }

    [UnityTest]
    public IEnumerator StartScene_ResultLoadFailureDoesNotRequestAgainOrChangeOutcome() =>
        VerifyWindowLoadFailure("GameEndedPopup", BattleOutcome.Victory);

    [UnityTest]
    public IEnumerator StartScene_SettingsLoadFailureReturnsToMenuWithQuit() =>
        VerifyWindowLoadFailure("SettingsPopup", BattleOutcome.Quit);

    private static IEnumerator VerifyWindowLoadFailure(string window, BattleOutcome outcome)
    {
        yield return WaitUntil("Загрузка меню из StartScene", () => FindActive<PlayButton>() != null);
        var project = ProjectContext.Instance.Container;
        var resources = new WindowLoads(project.Resolve<IResourceLoadService>(), failFirstWindow: window);
        project.Rebind<IResourceLoadService>().FromInstance(resources).AsSingle();
        Attempt first = null;
        yield return EnterAttempt(value => first = value);
        using var firstAttempt = first;

        var resultWindow = outcome == BattleOutcome.Victory;
        LogAssert.Expect(LogType.Exception, new Regex($"Test {window} prefab failure"));
        if (resultWindow)
            Expire(first.Timer);
        else
            yield return WaitUntil("Нажать Settings", () => Click(FindActive<SettingsButton>()?.GetComponent<Button>()));

        yield return WaitUntil($"Отказ {window}: возврат в MenuScene и выгрузка Survival", () =>
        {
            Assert.That(ResultPopups(), Is.Empty);
            Assert.That(UnityEngine.Object.FindObjectsByType<SettingsPopup>(), Is.Empty);
            return SceneManager.GetActiveScene().name == Constants.Scenes.MenuScene && !first.Scene.isLoaded;
        });
        Assert.That(resources.ResultRequests, Is.EqualTo(resultWindow ? 1 : 0));
        Assert.That(resources.SettingsRequests, Is.EqualTo(resultWindow ? 0 : 1));
        AssertFinished(first, outcome, $"Исход после отказа {window}");

        Attempt second = null;
        yield return EnterAttempt(value => second = value);
        using var secondAttempt = second;
        Assert.That(second.Run.Spec.RunId, Is.Not.EqualTo(first.Run.Spec.RunId));
        Assert.That(second.Run.IsLeaving, Is.False);
        Assert.That(FindActive<SettingsPopup>(), Is.Null);
        AssertActive(second);

        if (resultWindow)
        {
            Expire(second.Timer);
            yield return WaitUntil("Открыть Game over в новой попытке", () => ResultPopups().Length > 0);
            AssertFinished(second, BattleOutcome.Victory, "Итог новой попытки");
            Assert.That(AssertSinglePopup(second.Scene).Result, Is.SameAs(second.Run.Result));
        }
        else
        {
            yield return WaitUntil("Нажать Settings в новой попытке", () => Click(FindActive<SettingsButton>()?.GetComponent<Button>()));
            yield return WaitUntil("Открыть Settings в новой попытке", () => FindActive<SettingsPopup>() != null);
            AssertActive(second);
        }

        Assert.That(resources.ResultRequests, Is.EqualTo(resultWindow ? 2 : 0));
        Assert.That(resources.SettingsRequests, Is.EqualTo(resultWindow ? 0 : 2));
        AssertFinished(first, outcome, $"Исход первой попытки после повторного входа и открытия {window}");
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator StartScene_HeroAutomaticallyHitsEnemiesBeforeAndAfterResume()
    {
        Attempt attempt = null;
        yield return EnterAttempt(value => attempt = value);
        using var current = attempt;
        yield return ObserveAutomaticHit(attempt, "Первый автоматический выстрел");

        yield return WaitUntil("Открыть Settings после попадания", () =>
            ClickThroughRaycast(FindActive<SettingsButton>()?.GetComponent<Button>(), 1));
        yield return WaitUntil("Settings открылись", () => FindActive<SettingsPopup>() != null);
        yield return WaitUntil("Нажать Resume", () =>
            ClickThroughRaycast(FindButton(FindActive<SettingsPopup>(), "ResumeButton"), 1));
        yield return WaitUntil("Settings закрылись", () => FindActive<SettingsPopup>() == null);
        yield return ObserveAutomaticHit(attempt, "Автоматический выстрел после Resume");
        AssertActive(attempt);
    }

    private static IEnumerator ObserveAutomaticHit(Attempt attempt, string description)
    {
        var targets = attempt.Services.Resolve<IPlayerTargetObserver>();
        var enemies = attempt.Services.Resolve<IEnemyProvider>();
        var shots = attempt.Services.Resolve<IProjectilesProvider>();
        var hero = attempt.Holder.HeroRx.Value;
        IEnemy enemy = null;
        yield return WaitUntil($"{description}: дождаться штатного врага", () =>
        {
            enemy = targets.TargetRx.Value is { IsDead: false } target ? target : enemies.AliveEnemies.FirstOrDefault();
            return enemy != null;
        });

        var previousShots = shots.ActiveProjectiles.ToHashSet();
        var initialHealth = enemy.Health;
        var newShot = false;
        yield return WaitUntil($"{description}: новый снаряд и урон врагу", () =>
        {
            if (!enemy.IsDead)
                enemy.MoveTo(hero.Transform.position + Vector3.right * 6f);

            newShot |= shots.ActiveProjectiles.Any(shot => !previousShots.Contains(shot));
            return newShot && enemy.Health < initialHealth;
        }, 10);
        TestContext.Progress.WriteLine($"{description}: здоровье врага {initialHealth:F0} → {enemy.Health:F0}.");
    }

    private static IEnumerator EnterAttempt(Action<Attempt> capture)
    {
        yield return WaitUntil("Нажать Play в меню", () =>
            SceneManager.GetActiveScene().name == Constants.Scenes.MenuScene &&
            Click(FindActive<PlayButton>()?.GetComponent<Button>()));
        yield return WaitUntil("Survival загрузил героя", () =>
        {
            var scene = SceneManager.GetActiveScene();
            var context = scene.name == Constants.Scenes.SurvivalLevelScene ? FindActive<SceneContext>() : null;
            var services = context != null && context.HasResolved ? context.Container : null;
            var holder = services?.TryResolve<IHeroHolder>();
            if (holder?.HeroRx.Value == null)
                return false;

            capture(new Attempt(scene, services, holder));
            return true;
        });
    }

    private static void AssertFresh(Attempt attempt, HashSet<Guid> seenRunIds)
    {
        LevelRunSpec spec = attempt.Run.Spec;
        Assert.That(spec.RunId, Is.Not.EqualTo(Guid.Empty));
        Assert.That(seenRunIds.Add(spec.RunId), Is.True, $"Идентификатор попытки {spec.RunId} использован повторно.");
        Assert.That(spec.LevelKey, Is.EqualTo(Constants.Scenes.SurvivalLevelScene));
        Assert.That(spec.DurationSeconds, Is.EqualTo(120));
        Assert.That(attempt.Timer.Duration.TotalSeconds, Is.EqualTo(spec.DurationSeconds));
        Assert.That(attempt.Timer.IsOverRx.Value, Is.False);
        AssertActive(attempt);
    }

    private static void AssertActive(Attempt attempt)
    {
        Assert.That(attempt.Holder.HeroRx.Value, Is.Not.Null);
        Assert.That(attempt.Holder.HeroRx.Value.IsDead, Is.False);
        Assert.That(attempt.Run.Phase, Is.EqualTo(BattlePhase.Active));
        Assert.That(attempt.Run.Result, Is.Null);
        Assert.That(attempt.Events, Is.Empty);
        Assert.That(ResultPopups(), Is.Empty);
    }

    private static IEnumerator RejectStaleTimer(Attempt previous, Attempt current)
    {
        Assert.That(previous.Timer, Is.Not.SameAs(current.Timer));
        Assert.That(previous.Timer.IsOverRx.Value, Is.False, "Для проверки запоздалого сигнала нужен ещё не истёкший таймер попытки с поражением.");
        Expire(previous.Timer);
        yield return ObserveFor("Старый таймер: новая попытка остаётся активной", () =>
        {
            AssertFinished(previous, BattleOutcome.Defeat, "запоздалое истечение таймера предыдущей попытки");
            AssertActive(current);
        });
        TestContext.Progress.WriteLine("Survival старый таймер сохранил поражение прошлой попытки и активную фазу новой");
    }

    private static IEnumerator ResumeFromSettings(Attempt attempt, int cycle)
    {
        var label = $"Settings → Resume, цикл {cycle}";
        var joystick = FindActive<FloatingJoystick>();
        Assert.That(joystick, Is.Not.Null);
        var start = new Vector2(Screen.width * 0.05f, Screen.height * 0.12f);
        Canvas.ForceUpdateCanvases();
        var gesture = PointerAt(start, 1);
        gesture.pointerPressRaycast = Raycast(gesture);
        Assert.That(gesture.pointerPressRaycast.gameObject, Is.SameAs(joystick.gameObject), label);
        ExecuteEvents.Execute(joystick.gameObject, gesture, ExecuteEvents.pointerDownHandler);
        gesture.position += Vector2.right * 25f;
        ExecuteEvents.Execute(joystick.gameObject, gesture, ExecuteEvents.dragHandler);
        Assert.That(joystick.Direction.x, Is.GreaterThan(0), label);

        yield return WaitUntil($"{label} — открыть Settings вторым указателем", () =>
            ClickThroughRaycast(FindActive<SettingsButton>()?.GetComponent<Button>(), 2));
        SettingsPopup popup = null;
        yield return WaitUntil($"{label} — появление окна", () =>
        {
            popup = FindActive<SettingsPopup>();
            return popup != null;
        });
        Assert.That(UnityEngine.Object.FindObjectsByType<SettingsPopup>().Count(window => window.isActiveAndEnabled),
            Is.EqualTo(1), label);
        Canvas.ForceUpdateCanvases();
        var second = PointerAt(start, 2);
        Assert.That(Raycast(second).gameObject?.name, Is.EqualTo("Screen Blocker"), label);
        gesture.position += Vector2.down * 22f;
        ExecuteEvents.Execute(joystick.gameObject, gesture, ExecuteEvents.dragHandler);
        Assert.That(joystick.Direction.y, Is.LessThan(0), label);
        ExecuteEvents.Execute(joystick.gameObject, gesture, ExecuteEvents.pointerUpHandler);
        Assert.That(joystick.Direction, Is.EqualTo(Vector2.zero), label);
        AssertActive(attempt);

        yield return WaitUntil($"{label} — нажать Resume", () => ClickThroughRaycast(FindButton(popup, "ResumeButton"), 2));
        yield return WaitUntil($"{label} — закрытие окна", () => popup == null);
        Assert.That(Raycast(second).gameObject, Is.SameAs(joystick.gameObject), label);
        yield return ObserveFor($"{label} — активная попытка после закрытия", () =>
        {
            Assert.That(UnityEngine.Object.FindObjectsByType<SettingsPopup>().Any(window => window.isActiveAndEnabled),
                Is.False, label);
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(attempt.Scene), label);
            Assert.That(FindActive<SceneContext>()?.Container.Resolve<IBattleRun>(), Is.SameAs(attempt.Run), label);
            Assert.That(attempt.Run.IsLeaving, Is.False, label);
            AssertActive(attempt);
        });
        TestContext.Progress.WriteLine($"Survival {label} — продолжилась та же попытка");
    }

    private static IEnumerator ExpireDuringDeathAnimation(Attempt attempt, double startedAt)
    {
        var committed = attempt.Run.Result;
        var earliestFrame = Time.frameCount + 2;
        yield return WaitUntil("Позднее истечение: дождаться двух кадров после фиксации поражения",
            () => Time.frameCount >= earliestFrame, 5);

        Assert.That(Time.timeAsDouble - startedAt, Is.LessThan(DeathAnimationSeconds));
        Assert.That(ResultPopups(), Is.Empty);
        Assert.That(attempt.Timer.IsOverRx.Value, Is.False);
        var timerFrame = Time.frameCount;
        Expire(attempt.Timer);
        Assert.That(attempt.Run.Result, Is.SameAs(committed));
        AssertFinished(attempt, BattleOutcome.Defeat, "истечение во время анимации смерти");
        TestContext.Progress.WriteLine($"Survival: таймер истёк в кадре {timerFrame} до появления окна поражения");
    }

    private static void TriggerResult(Attempt attempt, Trigger trigger)
    {
        int? timerFrame = null;
        int? deathFrame = null;
        if (trigger == Trigger.Timeout || trigger == Trigger.TimeoutThenDeath)
        {
            timerFrame = Time.frameCount;
            Expire(attempt.Timer);
        }

        if (trigger != Trigger.Timeout)
        {
            IHero hero = attempt.Holder.HeroRx.Value;
            Assert.That(hero, Is.Not.Null);
            deathFrame = Time.frameCount;
            hero.TakeDamage(hero.Health + 1f);
            Assert.That(hero.IsDead, Is.True);
        }

        if (trigger == Trigger.DeathThenTimeout)
        {
            timerFrame = Time.frameCount;
            Expire(attempt.Timer);
        }

        if (timerFrame.HasValue && deathFrame.HasValue)
            Assert.That(deathFrame, Is.EqualTo(timerFrame), $"{trigger}: сигналы поступили в разных кадрах.");
        TestContext.Progress.WriteLine($"Survival {trigger}: кадр таймера {timerFrame?.ToString() ?? "—"}, " +
            $"кадр смертельного урона {deathFrame?.ToString() ?? "—"}");
    }

    private static void Expire(TimerData timer)
    {
        timer.SubtractDuration(timer.Duration);
        timer.Tick();
        Assert.That(timer.IsOverRx.Value, Is.True, "Таймер должен перейти в состояние истечения.");
    }

    private static void AssertFinished(Attempt attempt, BattleOutcome expected, string scenario)
    {
        Assert.That(attempt.Run.Phase, Is.EqualTo(BattlePhase.Finished), scenario);
        Assert.That(attempt.Run.Result, Is.Not.Null, scenario);
        Assert.That(attempt.Run.Result.RunId, Is.EqualTo(attempt.Run.Spec.RunId), scenario);
        Assert.That(attempt.Run.Result.Outcome, Is.EqualTo(expected), scenario);
        Assert.That(attempt.Events, Has.Count.EqualTo(1), scenario);
        var (published, phaseAtPublish, resultAtPublish) = attempt.Events[0];
        Assert.That(published, Is.EqualTo(attempt.Run.Result), scenario);
        Assert.That(phaseAtPublish, Is.EqualTo(BattlePhase.Finished), scenario);
        Assert.That(resultAtPublish, Is.EqualTo(published), scenario);
    }

    private static IEnumerator WaitUntil(string description, Func<bool> condition, double timeout = 20)
    {
        var deadline = Time.realtimeSinceStartupAsDouble + timeout;
        while (!condition())
        {
            Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), description);
            yield return null;
        }
    }

    private static IEnumerator ObserveFor(string description, Action sample)
    {
        var end = Time.timeAsDouble + SampleWindowSeconds;
        yield return WaitUntil(description, () =>
        {
            sample();
            return Time.timeAsDouble >= end;
        }, 5);
    }

    private static T FindActive<T>() where T : Behaviour =>
        UnityEngine.Object.FindObjectsByType<T>()
            .SingleOrDefault(value => value.isActiveAndEnabled && value.gameObject.scene == SceneManager.GetActiveScene());

    private static GameEndedPopup[] ResultPopups() =>
        UnityEngine.Object.FindObjectsByType<GameEndedPopup>()
            .Where(popup => popup.isActiveAndEnabled).ToArray();

    private static GameEndedPopup AssertSinglePopup(Scene scene)
    {
        var popups = ResultPopups();
        Assert.That(popups, Has.Length.EqualTo(1));
        Assert.That(popups[0].gameObject.scene, Is.EqualTo(scene));
        return popups[0];
    }

    private static Button FindButton(Behaviour popup, string name) =>
        popup == null ? null : popup.GetComponentsInChildren<Button>().Single(button => button.name == name);

    private static bool Click(Button button)
    {
        var eventSystem = EventSystem.current;
        if (button == null || !button.isActiveAndEnabled || !button.IsInteractable() ||
            eventSystem == null || !eventSystem.isActiveAndEnabled)
            return false;

        var pointer = new PointerEventData(eventSystem) { button = PointerEventData.InputButton.Left };
        return ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    private static PointerEventData PointerAt(Vector2 position, int id) => new(EventSystem.current)
    {
        position = position,
        pointerId = id,
        button = PointerEventData.InputButton.Left
    };

    private static RaycastResult Raycast(PointerEventData pointer)
    {
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        return hits.FirstOrDefault();
    }

    private static bool ClickThroughRaycast(Button button, int pointerId)
    {
        if (button == null || !button.isActiveAndEnabled || !button.IsInteractable())
            return false;

        var pointer = PointerAt(RectTransformUtility.WorldToScreenPoint(null, button.transform.position), pointerId);
        var hit = Raycast(pointer);
        if (hit.gameObject == null || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject) != button.gameObject)
            return false;

        return ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    private enum Trigger
    {
        Death,
        Timeout,
        TimeoutThenDeath,
        DeathThenTimeout,
        DeathThenLateTimeout,
        Quit
    }

    private sealed class Attempt : IDisposable
    {
        private readonly IDisposable _subscription;
        public readonly Scene Scene;
        public readonly DiContainer Services;
        public readonly IBattleRun Run;
        public readonly IHeroHolder Holder;
        public readonly TimerData Timer;
        public readonly List<(BattleResult Published, BattlePhase PhaseAtPublish, BattleResult ResultAtPublish)> Events = new();

        public Attempt(Scene scene, DiContainer services, IHeroHolder holder)
        {
            Scene = scene;
            Services = services;
            Run = services.Resolve<IBattleRun>();
            Holder = holder;
            Timer = services.Resolve<LevelTimer>().Timer;
            _subscription = services.Resolve<IEventBus>().Subscribe<BattleResult>(Capture, services.Resolve<ILifetime>());
        }

        private void Capture(BattleResult result) => Events.Add((result, Run.Phase, Run.Result));

        public void Dispose() => _subscription.Dispose();
    }

    private sealed class WindowLoads : IResourceLoadService
    {
        private readonly IResourceLoadService _inner;
        private readonly bool _delaySettings;
        private readonly string _failFirstWindow;
        private readonly UniTaskCompletionSource _gate = new();
        public int SettingsRequests { get; private set; }
        public int ResultRequests { get; private set; }
        public ILifetime ScreenLifetime { get; private set; }
        public bool IsWaiting => ScreenLifetime != null;

        public WindowLoads(IResourceLoadService inner, bool delaySettings = false, string failFirstWindow = null)
        {
            _inner = inner;
            _delaySettings = delaySettings;
            _failFirstWindow = failFirstWindow;
        }

        public async UniTask<T> LoadAsync<T>(string key, ILifetime lifetime)
        {
            if (key == "GameEndedPopup")
            {
                ResultRequests++;
                if (ResultRequests == 1 && key == _failFirstWindow)
                    throw new InvalidOperationException($"Test {key} prefab failure.");
            }
            var firstSettingsRequest = key == "SettingsPopup" && ++SettingsRequests == 1;
            if (firstSettingsRequest && key == _failFirstWindow)
                throw new InvalidOperationException($"Test {key} prefab failure.");

            var resource = await _inner.LoadAsync<T>(key, lifetime);
            if (firstSettingsRequest && _delaySettings)
            {
                ScreenLifetime = lifetime;
                await _gate.Task;
            }

            return resource;
        }

        public void Release() => _gate.TrySetResult();
        public UniTask<T> LoadAsync<T>(AssetReference reference, ILifetime lifetime) => _inner.LoadAsync<T>(reference, lifetime);
        public UniTask<T> LoadWithComponentAsync<T>(string key, ILifetime lifetime) where T : Component =>
            _inner.LoadWithComponentAsync<T>(key, lifetime);
        public UniTask<T> LoadWithComponentAsync<T>(AssetReference reference, ILifetime lifetime) where T : Component =>
            _inner.LoadWithComponentAsync<T>(reference, lifetime);
        public UniTask<T> LoadAndReleaseAsync<T>(string key) => _inner.LoadAndReleaseAsync<T>(key);
        public UniTask<T> LoadAndReleaseAsync<T>(AssetReference reference) => _inner.LoadAndReleaseAsync<T>(reference);
    }
}
#endif
