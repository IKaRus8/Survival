using System;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Providers.Level.Hero;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Hero;
using Logic.Interfaces.Unity.Player;
using UnityEngine;
using Zenject;

namespace Assets.Scripts.Logic.Services.Level.Defend.Hero
{
    public class DefendLevelHeroSpawner : IHeroSpawner
    {
        private readonly IAssetService _assetService;
        private readonly IHeroModelsProvider _heroModelsProvider;
        private readonly IBaseSceneObjectContainer _sceneObjectContainer;
        private readonly IAttackModelsProvider _attackModelsProvider;
        private readonly SceneContext _sceneContext;

        public DefendLevelHeroSpawner(
            IAssetService assetService,
            IHeroModelsProvider heroModelsProvider,
            IBaseSceneObjectContainer sceneObjectContainer,
            IAttackModelsProvider attackModelsProvider,
            SceneContext sceneContext)
        {
            _assetService = assetService;
            _heroModelsProvider = heroModelsProvider;
            _sceneObjectContainer = sceneObjectContainer;
            _attackModelsProvider = attackModelsProvider;
            _sceneContext = sceneContext;
        }

        public async UniTask<IHero> CreateAsync(string heroId)
        {
            var cancellationToken = _sceneContext.destroyCancellationToken;
            var heroPrefab = await _assetService.LoadAssetAsync<GameObject>(heroId);

            cancellationToken.ThrowIfCancellationRequested();
            var levelContainer = _sceneObjectContainer.LevelContainer;
            if (levelContainer == null || !levelContainer.gameObject.scene.isLoaded)
            {
                throw new OperationCanceledException();
            }

            var heroModel = _heroModelsProvider.GetHeroModel(heroId);
            var attackModel = _attackModelsProvider.GetAttackModel(heroModel.AttackModelId);
            var heroObject = GameObject.Instantiate(heroPrefab, levelContainer, true);

            try
            {
                var hero = heroObject.GetComponent<IHero>();
                hero.Initialize(heroModel, attackModel);
                return hero;
            }
            catch
            {
                GameObject.Destroy(heroObject);
                throw;
            }
        }
    }
}
