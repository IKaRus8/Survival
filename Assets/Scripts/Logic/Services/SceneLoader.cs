using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Logic.Interfaces.Services;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace Logic.Services
{
    public class SceneLoader : ISceneLoader
    {
        private readonly LinkedList<Transition> _transitions = new();
        private bool _loading;

        /// <summary>Активирует сцены по порядку запросов. Соседние запросы одной сцены разделяют результат.</summary>
        public UniTask LoadSceneAsync(string sceneName)
        {
            var last = _transitions.Last?.Value;
            if (last != null && last.SceneName == sceneName)
            {
                return last.Completion.Task;
            }

            var transition = new Transition(sceneName);
            _transitions.AddLast(transition);
            if (!_loading)
            {
                _loading = true;
                LoadTransitionsAsync().Forget();
            }

            return transition.Completion.Task;
        }

        public UniTask LoadMenuSceneAsync() => LoadSceneAsync(Constants.Scenes.MenuScene);

        public UniTask LoadSurvivalLevelSceneAsync() => LoadSceneAsync(Constants.Scenes.SurvivalLevelScene);

        public UniTask LoadDefendLevelSceneAsync() => LoadSceneAsync(Constants.Scenes.DefendLevelScene);

        private async UniTask LoadTransitionsAsync()
        {
            while (_transitions.First is { } first)
            {
                var transition = first.Value;
                Exception error = null;
                try
                {
                    await LoadAddressableSceneAsync(transition.SceneName);
                }
                catch (Exception exception)
                {
                    error = exception;
                }

                _transitions.RemoveFirst();
                if (error == null)
                {
                    transition.Completion.TrySetResult();
                }
                else
                {
                    transition.Completion.TrySetException(error);
                }
            }

            _loading = false;
        }

        private static async UniTask LoadAddressableSceneAsync(string sceneName)
        {
            // Успешный дескриптор Addressables освобождает при выгрузке сцены.
            var handle = Addressables.LoadSceneAsync(sceneName, LoadSceneMode.Single,
                SceneReleaseMode.ReleaseSceneWhenSceneUnloaded, activateOnLoad: true);
            try
            {
                // UniTask передаёт исходную ошибку без дополнительной ссылки на дескриптор.
                await handle.ToUniTask();
            }
            catch
            {
                if (handle.IsValid() && handle.Status == AsyncOperationStatus.Failed)
                {
                    Addressables.Release(handle);
                }

                throw;
            }
        }

        private sealed class Transition
        {
            public readonly string SceneName;
            public readonly UniTaskCompletionSource Completion = new();

            public Transition(string sceneName)
            {
                SceneName = sceneName;
            }
        }
    }
}
