using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Features.Enemies.Interfaces;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Enemy;
using R3;
using UnityEngine;

namespace Logic.Services
{
    public abstract class EnemySpawnerBase : IPauseHandler, IDisposable
    {
        protected abstract string EnemyId { get; }

        private readonly IEnemySpawnSettingsProvider _spawnSettings;
        private readonly IEnemyFactory _factory;
        private readonly IEnemyRegistry _enemies;

        private IDisposable _spawnSubscription;
        private CancellationTokenSource _spawnLifetime;
        private bool _spawning;
        private bool _disposed;

        protected EnemySpawnerBase(
            IEnemySpawnSettingsProvider spawnSettings,
            IEnemyFactory factory,
            IEnemyRegistry enemies)
        {
            _spawnSettings = spawnSettings;
            _factory = factory;
            _enemies = enemies;

            Resume();
        }

        public void Pause()
        {
            _spawnSubscription?.Dispose();
            _spawnSubscription = null;
            _spawnLifetime?.Cancel();
            _spawnLifetime?.Dispose();
            _spawnLifetime = null;
        }

        public void Resume()
        {
            if (_disposed || _spawnLifetime != null)
            {
                return;
            }

            _spawnLifetime = new CancellationTokenSource();
            var token = _spawnLifetime.Token;
            _spawnSubscription = Observable.Interval(_spawnSettings.SpawnCooldown)
                .Subscribe(_ => SpawnEnemy(token).Forget());
        }

        /// <summary>Выбирает доступную позицию появления на текущем уровне.</summary>
        protected abstract Vector3? GetSpawnPosition();

        private async UniTask SpawnEnemy(CancellationToken cancellationToken)
        {
            if (_spawning || cancellationToken.IsCancellationRequested)
            {
                return;
            }

            var spawnProbability = _spawnSettings.GetChanceForSpawn();
            if (RandomHelper.GetChance() > spawnProbability)
            {
                return;
            }

            var enemy = _enemies.FindReusable(EnemyId);
            if (enemy != null)
            {
                var position = GetSpawnPosition();
                if (position.HasValue)
                {
                    enemy.MoveTo(position.Value);
                    enemy.ReInitialize();
                    if (!_enemies.TryRegister(enemy))
                        throw new InvalidOperationException($"Не удалось повторно зарегистрировать врага '{EnemyId}'.");
                }

                return;
            }

            _spawning = true;
            try
            {
                await _factory.CreateAsync(EnemyId, GetSpawnPosition, cancellationToken);
            }
            finally
            {
                _spawning = false;
            }
        }

        public void Dispose()
        {
            _disposed = true;
            Pause();
        }
    }
}
