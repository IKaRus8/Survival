using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Providers.Level.Hero;
using Logic.Interfaces.Services.Level;
using Logic.Services.Level;
using Logic.Services.Level.Hero;
using UnityEngine;
using Zenject;

namespace Assets.Scripts.Logic.Services.Level.Defend.Hero
{
    public class DefendLevelHeroSpawner : HeroSpawner
    {
        public DefendLevelHeroSpawner(
            LevelPrefabCache prefabs,
            IHeroModelsProvider heroModelsProvider,
            IBaseSceneObjectContainer sceneObjects,
            IAttackModelsProvider attackModelsProvider,
            IInstantiator instantiator)
            : base(prefabs, heroModelsProvider, sceneObjects, attackModelsProvider, instantiator)
        {
        }

        protected override Vector3 GetSpawnPosition(GameObject prefab) => prefab.transform.position;
    }
}
