using System;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Unity;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level
{
    public class OrbSpawner : IOrbSpawner
    {
        private readonly LevelPrefabCache _prefabs;
        private readonly ILevelSceneObjectContainer _sceneObjects;
        private readonly IOrbsProvider _orbs;
        private readonly IInstantiator _instantiator;

        public OrbSpawner(
            LevelPrefabCache prefabs,
            ILevelSceneObjectContainer sceneObjects,
            IOrbsProvider orbs,
            IInstantiator instantiator)
        {
            _prefabs = prefabs;
            _sceneObjects = sceneObjects;
            _orbs = orbs;
            _instantiator = instantiator;
        }

        public async UniTask SpawnOrb(string orbId, Vector3 position)
        {
            var prefab = await _prefabs.LoadAsync(orbId);
            var parent = _sceneObjects.OrbsContainer;
            _prefabs.EnsureCanInstantiate(parent);

            var instance = _instantiator.InstantiatePrefab(prefab, position, prefab.transform.rotation, parent);
            try
            {
                var orb = instance.GetComponent<IOrb>();
                if (orb == null)
                {
                    throw new InvalidOperationException($"У префаба '{orbId}' нет IOrb.");
                }

                orb.MoveTo(position);
                _prefabs.EnsureCanInstantiate(parent);
                _orbs.AddOrb(orb);
            }
            catch
            {
                UnityEngine.Object.Destroy(instance);
                throw;
            }
        }
    }
}
