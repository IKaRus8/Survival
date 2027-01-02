using System;
using System.Collections.Generic;
using System.Threading;
using Core.ResourceLoader;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Features.Battle.Interfaces;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level
{
    /// <summary>Хранит готовые и загружаемые префабы игровых фабрик на срок сцены.</summary>
    public sealed class LevelPrefabCache : IDisposable
    {
        private readonly IResourceLoadService _resources;
        private readonly ILifetime _sceneLifetime;
        private readonly IBattleRun _battleRun;
        private readonly CancellationTokenRegistration _sceneEnd;
        private readonly Dictionary<string, Entry> _entries = new();
        private bool _disposed;

        /// <summary>Использует проектный загрузчик и границу текущей игровой сцены.</summary>
        public LevelPrefabCache(
            IResourceLoadService resources,
            ILifetime sceneLifetime,
            [InjectOptional] IBattleRun battleRun)
        {
            _resources = resources;
            _sceneLifetime = sceneLifetime;
            _battleRun = battleRun;
            _sceneEnd = sceneLifetime.CancellationToken.Register(Dispose);
        }

        /// <summary>Показывает, что уровень ещё принимает новые игровые объекты.</summary>
        public bool IsCurrent => !_disposed && _sceneLifetime.IsOngoing && _battleRun?.IsLeaving != true;

        /// <summary>Загружает префаб по ключу и делит одно ожидание между запросами сцены.</summary>
        public async UniTask<GameObject> LoadAsync(string key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsCurrent)
            {
                throw new OperationCanceledException();
            }

            if (!_entries.TryGetValue(key, out var entry))
            {
                entry = new Entry();
                _entries.Add(key, entry);
                LoadEntry(key, entry).Forget();
            }

            return await entry.Completion.Task.AttachExternalCancellation(cancellationToken);
        }

        /// <summary>Проверяет сцену и родителя после ожидания, перед созданием экземпляра.</summary>
        public void EnsureCanInstantiate(Transform parent, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsCurrent || parent == null || !parent.gameObject.scene.isLoaded)
            {
                throw new OperationCanceledException();
            }
        }

        /// <summary>Завершает загрузки и освобождает время жизни префабов.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _sceneEnd.Dispose();
            foreach (var entry in _entries.Values)
            {
                entry.Completion.TrySetCanceled();
                entry.Lifetime.Dispose();
            }

            _entries.Clear();
        }

        private async UniTask LoadEntry(string key, Entry entry)
        {
            try
            {
                var prefab = await _resources.LoadAsync<GameObject>(key, entry.Lifetime);
                if (prefab == null)
                {
                    throw new InvalidOperationException($"Addressables не вернул префаб '{key}'.");
                }

                entry.Completion.TrySetResult(prefab);
            }
            catch (Exception error)
            {
                // Core освободит дескриптор завершённой попытки загрузки в PreUpdate.
                entry.Lifetime.Dispose();
                if (_disposed)
                {
                    return;
                }

                _entries.Remove(key);
                if (error is OperationCanceledException canceled)
                {
                    entry.Completion.TrySetCanceled(canceled.CancellationToken);
                    return;
                }

                entry.Completion.TrySetException(error);
            }
        }

        private sealed class Entry
        {
            public readonly Lifetime Lifetime = new();
            public readonly UniTaskCompletionSource<GameObject> Completion = new();
        }
    }
}
