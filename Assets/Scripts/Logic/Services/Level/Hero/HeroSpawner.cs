using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Providers.Level.Hero;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Hero;
using Logic.Interfaces.Unity.Player;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level.Hero
{
    public class HeroSpawner : IHeroSpawner
    {
        private readonly LevelPrefabCache _prefabs;
        private readonly IHeroModelsProvider _heroModelsProvider;
        private readonly IBaseSceneObjectContainer _sceneObjects;
        private readonly IAttackModelsProvider _attackModelsProvider;
        private readonly IInstantiator _instantiator;

        public HeroSpawner(
            LevelPrefabCache prefabs,
            IHeroModelsProvider heroModelsProvider,
            IBaseSceneObjectContainer sceneObjects,
            IAttackModelsProvider attackModelsProvider,
            IInstantiator instantiator)
        {
            _prefabs = prefabs;
            _heroModelsProvider = heroModelsProvider;
            _sceneObjects = sceneObjects;
            _attackModelsProvider = attackModelsProvider;
            _instantiator = instantiator;
        }

        /// <inheritdoc/>
        public async UniTask<IHero> CreateAsync(string heroId, CancellationToken cancellationToken = default)
        {
            var prefab = await _prefabs.LoadAsync(heroId, cancellationToken);
            var parent = _sceneObjects.LevelContainer;
            _prefabs.EnsureCanInstantiate(parent, cancellationToken);

            var heroModel = _heroModelsProvider.GetHeroModel(heroId);
            var attackModel = _attackModelsProvider.GetAttackModel(heroModel.AttackModelId);
            var instance = _instantiator.InstantiatePrefab(
                prefab, GetSpawnPosition(prefab), prefab.transform.rotation, parent);
            try
            {
                var hero = instance.GetComponent<IHero>();
                if (hero == null)
                {
                    throw new InvalidOperationException($"У префаба '{heroId}' нет IHero.");
                }

                hero.Initialize(heroModel, attackModel);
                _prefabs.EnsureCanInstantiate(parent, cancellationToken);
                return hero;
            }
            catch
            {
                UnityEngine.Object.Destroy(instance);
                throw;
            }
        }

        /// <summary>Выбирает игровую позицию появления героя.</summary>
        protected virtual Vector3 GetSpawnPosition(GameObject prefab) => RandomHelper.GetRandomVector(6f);
    }
}
