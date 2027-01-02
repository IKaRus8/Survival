using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Features.Enemies.Interfaces;
using JetBrains.Annotations;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Unity.Enemy;
using UnityEngine;

namespace Logic.Providers.Level.Enemies
{
    [UsedImplicitly]
    public class EnemyProvider : IEnemyProvider, IEnemyRegistry, IDisposable
    {
        private const long ConfirmedDead = 0;
        private readonly Dictionary<IEnemy, long> _activations = new();
        private long _lastActivation;
        private bool _disposed;

        /// <inheritdoc/>
        public IReadOnlyCollection<IEnemy> AliveEnemies => _activations.Where(IsActive).Select(entry => entry.Key).ToArray();

        /// <inheritdoc/>
        public int AliveEnemyCount => _activations.Count(IsActive);

        /// <inheritdoc/>
        public long GetActivation(IEnemy enemy) => IsAlive(enemy) && _activations.TryGetValue(enemy, out var activation)
            ? activation
            : 0;

        /// <inheritdoc/>
        public bool TryRegister(IEnemy enemy)
        {
            if (_disposed || !IsAlive(enemy) ||
                (_activations.TryGetValue(enemy, out var previous) && previous != ConfirmedDead))
            {
                return false;
            }

            _activations[enemy] = ++_lastActivation;
            return true;
        }

        /// <inheritdoc/>
        public IEnemy FindReusable(string id) => _activations.FirstOrDefault(entry =>
            entry.Value == ConfirmedDead && Exists(entry.Key) && !entry.Key.Active && entry.Key.Id == id).Key;

        /// <inheritdoc/>
        public IReadOnlyCollection<IEnemy> GetPendingDeaths()
        {
            List<IEnemy> pending = null;
            List<IEnemy> destroyed = null;
            foreach (var entry in _activations)
            {
                var enemy = entry.Key;
                if (!Exists(enemy))
                    (destroyed ??= new List<IEnemy>()).Add(enemy);
                else if (entry.Value != ConfirmedDead && NeedsDeath(enemy))
                    (pending ??= new List<IEnemy>()).Add(enemy);
            }

            if (destroyed != null)
            {
                foreach (var enemy in destroyed)
                    _activations.Remove(enemy);
            }

            return pending == null ? Array.Empty<IEnemy>() : pending;
        }

        /// <inheritdoc/>
        public bool TryConfirmDeath(IEnemy enemy, out Vector3 position)
        {
            position = default;
            if (!NeedsDeath(enemy) || !_activations.TryGetValue(enemy, out var activation) || activation == ConfirmedDead)
                return false;

            var deathPosition = enemy.Position;
            enemy.Die().Forget();
            if (!Exists(enemy) || !enemy.IsDead ||
                !_activations.TryGetValue(enemy, out var current) || current != activation)
            {
                return false;
            }

            _activations[enemy] = ConfirmedDead;
            position = deathPosition;
            return true;
        }

        private static bool IsActive(KeyValuePair<IEnemy, long> entry) =>
            entry.Value != ConfirmedDead && IsAlive(entry.Key);

        private static bool IsAlive(IEnemy enemy) => Exists(enemy) && enemy.Active && !enemy.IsDead && enemy.Health > 0f;

        private static bool NeedsDeath(IEnemy enemy) => Exists(enemy) && enemy.Active && !enemy.IsDead && enemy.Health <= 0f;

        private static bool Exists(IEnemy enemy) =>
            enemy != null && (enemy is not UnityEngine.Object unityObject || unityObject != null);

        public void Dispose()
        {
            _disposed = true;
            _activations.Clear();
        }
    }
}
