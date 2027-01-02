#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Services.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Zenject;

public sealed class SurvivalScenePlayModeTests
{
    private const string StartScenePath = "Assets/Scenes/StartScene.unity";
    private const string PreviousSceneKey = "SurvivalScenePlayModeTests.PreviousScene";
    private const string RestoreSceneKey = "SurvivalScenePlayModeTests.RestoreScene";
    private const string MissingSceneKey = "surv4_test_missing_scene";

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
    public IEnumerator StartScene_FailedSceneHandleIsReleasedAndNextTransitionSucceeds()
    {
        yield return WaitFor("первое меню с дескриптором Addressables", MenuIsReady);
        var menu = SceneManager.GetActiveScene();
        var project = ProjectContext.Instance.Container;
        var scenes = project.Resolve<ISceneLoader>();
        var failedHandle = default(AsyncOperationHandle);
        var capturedFailure = false;
        var previousHandler = ResourceManager.ExceptionHandler;
        ResourceManager.ExceptionHandler = (handle, exception) =>
        {
            if (exception is InvalidKeyException invalidKey && Equals(invalidKey.Key, MissingSceneKey))
            {
                failedHandle = handle;
                capturedFailure = handle.IsValid();
                return;
            }

            previousHandler?.Invoke(handle, exception);
        };

        try
        {
            var failed = scenes.LoadSceneAsync(MissingSceneKey);
            yield return WaitFor("отказ загрузки сцены передан вызывающему", () => failed.Status.IsCompleted());
            Assert.Throws<InvalidKeyException>(() => failed.GetAwaiter().GetResult());
            Assert.That(capturedFailure, Is.True, "Addressables вернул действительный дескриптор отказа.");
            yield return WaitFor("дескриптор отказа освобождён", () => !failedHandle.IsValid());
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(menu));
        }
        finally
        {
            ResourceManager.ExceptionHandler = previousHandler;
        }

        var next = LoadAttempt(project.Resolve<ILevelLoader>());
        yield return WaitFor("после отказа активировался Survival", () => next.Status.IsCompleted());
        var attempt = next.GetAwaiter().GetResult();
        Assert.That(attempt.Handle.IsValid(), Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator StartScene_MenuRequestedDuringLevelLoadRunsAfterActivationAndReleasesSceneHandles()
    {
        yield return WaitFor("первое меню с дескриптором Addressables", MenuIsReady);
        var project = ProjectContext.Instance.Container;
        var scenes = project.Resolve<ISceneLoader>();
        var levels = project.Resolve<ILevelLoader>();
        var baseline = SceneHandles().Count;
        Assert.That(baseline, Is.EqualTo(1), "После StartScene отслеживается только меню.");
        var firstMenu = SceneManager.GetActiveScene();
        var firstMenuHandle = HandleFor(firstMenu);
        var loadedScenes = new List<string>();
        void RecordLoadedScene(Scene scene, LoadSceneMode mode) => loadedScenes.Add(scene.name);
        SceneManager.sceneLoaded += RecordLoadedScene;
        try
        {
            var first = LoadAttempt(levels);
            Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Pending), "Первый уровень ещё загружается.");
            var returnToMenu = scenes.LoadMenuSceneAsync();
            var repeatedReturn = scenes.LoadSceneAsync(Constants.Scenes.MenuScene);
            Assert.That(returnToMenu.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(repeatedReturn.Status, Is.EqualTo(UniTaskStatus.Pending));
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(firstMenu));
            var bothReturns = UniTask.WhenAll(returnToMenu, repeatedReturn);

            yield return WaitFor("быстрый выход завершился", () => first.Status.IsCompleted() && bothReturns.Status.IsCompleted());
            var firstAttempt = first.GetAwaiter().GetResult();
            bothReturns.GetAwaiter().GetResult();
            yield return AssertReturnedToMenu(firstAttempt, baseline);
            Assert.That(firstMenuHandle.IsValid(), Is.False, "Исходное меню выгружено при входе на уровень.");
            var secondMenuHandle = HandleFor(SceneManager.GetActiveScene());

            var second = LoadAttempt(levels);
            yield return WaitFor("вторая попытка активировалась", () => second.Status.IsCompleted());
            var secondAttempt = second.GetAwaiter().GetResult();
            Assert.That(secondAttempt.Run.Spec.RunId, Is.Not.EqualTo(firstAttempt.Run.Spec.RunId));
            Assert.That(secondAttempt.Run.Phase, Is.EqualTo(BattlePhase.Active));

            var exit = secondAttempt.Services.Resolve<LevelMenuExit>().LoadMenuAsync();
            yield return WaitFor("штатный выход завершился", () => exit.Status.IsCompleted());
            exit.GetAwaiter().GetResult();
            yield return AssertReturnedToMenu(secondAttempt, baseline);
            Assert.That(secondMenuHandle.IsValid(), Is.False, "Промежуточное меню выгружено при входе на уровень.");
            Assert.That(loadedScenes, Is.EqualTo(new[]
            {
                Constants.Scenes.SurvivalLevelScene, Constants.Scenes.MenuScene,
                Constants.Scenes.SurvivalLevelScene, Constants.Scenes.MenuScene
            }));
            LogAssert.NoUnexpectedReceived();
        }
        finally
        {
            SceneManager.sceneLoaded -= RecordLoadedScene;
        }
    }

    private static async UniTask<Attempt> LoadAttempt(ILevelLoader loader)
    {
        await loader.LoadLevel();
        var scene = SceneManager.GetActiveScene();
        Assert.That(scene.name, Is.EqualTo(Constants.Scenes.SurvivalLevelScene));
        var context = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SceneContext>()).Single();
        var run = context.Container.Resolve<IBattleRun>();
        Assert.That(run.Spec.RunId, Is.Not.EqualTo(Guid.Empty));
        Assert.That(run.Spec.LevelKey, Is.EqualTo(Constants.Scenes.SurvivalLevelScene));
        Assert.That(run.Spec.DurationSeconds, Is.EqualTo(120));
        return new Attempt(scene, HandleFor(scene), context.Container, run);
    }

    private static IEnumerator AssertReturnedToMenu(Attempt attempt, int baseline)
    {
        yield return WaitFor("в меню осталось исходное число дескрипторов сцен", () =>
            MenuIsReady() && !attempt.Scene.isLoaded && !attempt.Handle.IsValid() && SceneHandles().Count == baseline);
        Assert.That(attempt.Run.Result?.Outcome, Is.EqualTo(BattleOutcome.Quit));
    }

    private static bool MenuIsReady()
    {
        var scene = SceneManager.GetActiveScene();
        return scene.name == Constants.Scenes.MenuScene && SceneHandles().Any(handle => IsHandleFor(handle, scene));
    }

    private static AsyncOperationHandle HandleFor(Scene scene) =>
        SceneHandles().Single(handle => IsHandleFor(handle, scene));

    private static bool IsHandleFor(AsyncOperationHandle handle, Scene scene) =>
        handle.IsValid() && handle.Status == AsyncOperationStatus.Succeeded &&
        handle.Result is SceneInstance instance && instance.Scene == scene;

    private static IReadOnlyCollection<AsyncOperationHandle> SceneHandles()
    {
        // Реестр Addressables 4.2.0 читается только в тесте, без удержания ссылок пакета.
        var instance = typeof(Addressables).GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
        var field = instance?.GetType().GetField("m_SceneInstances", BindingFlags.Instance | BindingFlags.NonPublic);
        var handles = field?.GetValue(instance) as IReadOnlyCollection<AsyncOperationHandle>;
        Assert.That(handles, Is.Not.Null, "Не найден реестр дескрипторов сцен Addressables.");
        return handles;
    }

    private static IEnumerator WaitFor(string description, Func<bool> condition)
    {
        var deadline = Time.realtimeSinceStartupAsDouble + 20;
        while (!condition())
        {
            Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), description);
            yield return null;
        }
    }

    private readonly struct Attempt
    {
        public readonly Scene Scene;
        public readonly AsyncOperationHandle Handle;
        public readonly DiContainer Services;
        public readonly IBattleRun Run;

        public Attempt(Scene scene, AsyncOperationHandle handle, DiContainer services, IBattleRun run)
        {
            Scene = scene;
            Handle = handle;
            Services = services;
            Run = run;
        }
    }
}
#endif
