using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Features.Enemies.Interfaces;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Enemy;
using Logic.Interfaces.Unity.Enemy;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level.Enemy
{
    public class EnemyFactory : IEnemyFactory
    {
        private readonly IInstantiator _instantiator;
        private readonly LevelPrefabCache _prefabs;
        private readonly IBaseSceneObjectContainer _sceneObjects;
        private readonly IEnemyModelsProvider _enemyModels;
        private readonly IAttackModelsProvider _attackModels;
        private readonly IEnemyRegistry _enemies;

        public EnemyFactory(
            IInstantiator instantiator,
            LevelPrefabCache prefabs,
            IBaseSceneObjectContainer sceneObjects,
            IEnemyModelsProvider enemyModels,
            IAttackModelsProvider attackModels,
            IEnemyRegistry enemies)
        {
            _instantiator = instantiator;
            _prefabs = prefabs;
            _sceneObjects = sceneObjects;
            _enemyModels = enemyModels;
            _attackModels = attackModels;
            _enemies = enemies;
        }

        /// <inheritdoc/>
        public async UniTask CreateAsync(string id, Func<Vector3?> getPosition, CancellationToken cancellationToken)
        {
            var prefab = await _prefabs.LoadAsync(id, cancellationToken);
            var parent = _sceneObjects.EnemiesContainer;
            _prefabs.EnsureCanInstantiate(parent, cancellationToken);

            var position = getPosition();
            if (!position.HasValue)
            {
                return;
            }

            var model = _enemyModels.GetEnemyModel(id);
            var attackModel = _attackModels.GetAttackModel(model.AttackModelId);
            var instance = _instantiator.InstantiatePrefab(prefab, position.Value, prefab.transform.rotation, parent);
            try
            {
                var enemy = instance.GetComponent<IEnemy>();
                if (enemy == null)
                {
                    throw new InvalidOperationException($"У префаба '{id}' нет IEnemy.");
                }

                enemy.Initialize(model, attackModel);
                enemy.ReInitialize();
                _prefabs.EnsureCanInstantiate(parent, cancellationToken);
                if (!_enemies.TryRegister(enemy))
                {
                    throw new InvalidOperationException($"Не удалось зарегистрировать созданного врага '{id}'.");
                }
            }
            catch
            {
                UnityEngine.Object.Destroy(instance);
                throw;
            }
        }
    }
}
