using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Core.Pools;
using Core.ResourceLoader;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Models.Attack;
using Logic.Interfaces.Providers.Level.Projectiles;
using Logic.Interfaces.Services.Level.Projectiles;
using Logic.Interfaces.Unity.Projectiles;
using Logic.Unity.Projectiles;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Zenject;
using Object = UnityEngine.Object;

namespace Logic.Providers.Level.Projectiles
{
    /// <summary>Связывает пул Core с игровым учётом выстрелов и попаданий.</summary>
    public sealed class ProjectilesProvider : IProjectilesProvider, IProjectileFabric, IDisposable
    {
        private const int InitialCount = 10;

        private readonly IInstantiator _instantiator;
        private readonly IResourceLoadService _resources;
        private readonly ILifetime _sceneLifetime;
        private readonly AssetReference _prefab;
        private readonly Transform _parent;
        private readonly HashSet<Activation> _active = new();
        private PoolSession _pool;
        private bool _disposed;

        /// <inheritdoc/>
        public IReadOnlyCollection<IProjectile> ActiveProjectiles => _active.ToArray();

        /// <summary>Начинает прогрев сценического пула из указанного префаба.</summary>
        public ProjectilesProvider(
            IInstantiator instantiator,
            IResourceLoadService resources,
            ILifetime sceneLifetime,
            AssetReference prefab,
            Transform parent)
        {
            _instantiator = instantiator;
            _resources = resources;
            _sceneLifetime = sceneLifetime;
            _prefab = prefab;
            _parent = parent;
            _pool = CreatePool();
        }

        /// <inheritdoc/>
        public async UniTask<bool> SpawnAsync(
            RangeAttackModel attackModel,
            Func<(Vector3 Start, Vector3 End)?> getShot,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_disposed || !_sceneLifetime.IsOngoing)
            {
                return false;
            }

            var pool = _pool ??= CreatePool();
            Projectile projectile;
            try
            {
                projectile = await pool.Controller.SpawnAsync(cancellationToken);
                pool.HasSpawned = true;
            }
            catch when (!cancellationToken.IsCancellationRequested && !pool.HasSpawned && _pool == pool)
            {
                // После сбоя прогрева Core сохраняет ошибку. Следующий запрос начнёт новый прогрев.
                _pool = null;
                pool.Dispose();
                throw;
            }

            var registered = false;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var shot = getShot();
                cancellationToken.ThrowIfCancellationRequested();
                if (!shot.HasValue || _disposed || !_sceneLifetime.IsOngoing)
                {
                    return false;
                }

                var (start, end) = shot.Value;
                projectile.Initialize(attackModel, start, (end - start).normalized);
                registered = _active.Add(new Activation(projectile));
                return registered;
            }
            finally
            {
                if (!registered)
                {
                    pool.Controller.Despawn(projectile);
                }
            }
        }

        /// <inheritdoc/>
        public bool TryFinish(IProjectile projectile, Action<IProjectile> onHit)
        {
            if (projectile is not Activation activation || !_active.Remove(activation))
            {
                return false;
            }

            var pool = _pool;
            try
            {
                onHit?.Invoke(activation);
            }
            finally
            {
                activation.MarkFinished();
                pool.Controller.Despawn(activation.Instance);
            }

            return true;
        }

        /// <summary>Завершает пул и снимает с учёта снаряды сцены.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var activation in _active)
            {
                activation.MarkFinished();
            }

            _active.Clear();
            var pool = _pool;
            _pool = null;
            pool?.Dispose();
        }

        private PoolSession CreatePool()
        {
            var pool = new PoolSession(new PoolController<Projectile>(_instantiator, _resources, _prefab), _parent);
            pool.Controller.Init(InitialCount, pool.Root.transform, pool.Lifetime);
            return pool;
        }

        private sealed class Activation : IProjectile
        {
            private bool _finished;

            public Projectile Instance { get; }
            public float Damage => Instance.Damage;
            public Vector3 Position => Instance.Position;
            public string DestroyVfxId => Instance.DestroyVfxId;
            public bool IsExpired => _finished || Instance.IsExpired;

            public Activation(Projectile instance)
            {
                Instance = instance;
            }

            public void MarkFinished() => _finished = true;
        }

        private sealed class PoolSession : IDisposable
        {
            public readonly PoolController<Projectile> Controller;
            public readonly Lifetime Lifetime = new();
            public readonly GameObject Root;
            public bool HasSpawned;

            public PoolSession(PoolController<Projectile> controller, Transform parent)
            {
                Controller = controller;
                Root = new GameObject("Projectiles Pool");
                Root.transform.SetParent(parent, false);
            }

            public void Dispose()
            {
                Controller.Dispose();
                if (Root != null)
                {
                    Root.SetActive(false);
                    Object.Destroy(Root);
                }

                Lifetime.Dispose();
            }
        }
    }
}
