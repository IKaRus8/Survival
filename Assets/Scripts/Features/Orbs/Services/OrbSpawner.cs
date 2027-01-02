using System;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Features.Orbs.Services;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Unity;
using Logic.Unity.Orbs;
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
        private readonly OrbLifetime _lifetime;

        public OrbSpawner(
            LevelPrefabCache prefabs,
            ILevelSceneObjectContainer sceneObjects,
            IOrbsProvider orbs,
            IInstantiator instantiator,
            [InjectOptional] OrbLifetime lifetime = null)
        {
            _prefabs = prefabs;
            _sceneObjects = sceneObjects;
            _orbs = orbs;
            _instantiator = instantiator;
            _lifetime = lifetime;
        }

        public async UniTask SpawnOrb(string orbId, Vector3 position)
        {
            EnsureActive();
            var token = _lifetime?.Token ?? default;
            var prefab = await _prefabs.LoadAsync(orbId, token);
            var parent = _sceneObjects.OrbsContainer;
            EnsureActive();
            _prefabs.EnsureCanInstantiate(parent, token);

            var isHeal = orbId == Constants.Orbs.HealOrb;
            if (isHeal && prefab.GetComponent<HealOrb>() == null)
                throw new InvalidOperationException($"У префаба '{orbId}' нет HealOrb.");

            var instance = _instantiator.InstantiatePrefab(prefab, position, prefab.transform.rotation, parent);
            try
            {
                var orb = isHeal ? instance.GetComponent<HealOrb>() : instance.GetComponent<IOrb>();
                if (orb == null)
                {
                    throw new InvalidOperationException($"У префаба '{orbId}' нет IOrb.");
                }

                orb.MoveTo(position);
                EnsureActive();
                _prefabs.EnsureCanInstantiate(parent, token);
                _orbs.AddOrb(orb);
            }
            catch
            {
                UnityEngine.Object.Destroy(instance);
                throw;
            }
        }

        private void EnsureActive()
        {
            if (_lifetime?.IsActive == false)
                throw new OperationCanceledException(_lifetime.Token);
        }
    }
}
