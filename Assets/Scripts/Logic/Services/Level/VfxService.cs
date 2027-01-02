using Cysharp.Threading.Tasks;
using Logic.Interfaces.Services.Level;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level
{
    public class VfxService : IVfxService
    {
        private readonly LevelPrefabCache _prefabs;
        private readonly IBaseSceneObjectContainer _sceneObjects;
        private readonly IInstantiator _instantiator;

        public VfxService(
            LevelPrefabCache prefabs,
            IBaseSceneObjectContainer sceneObjects,
            IInstantiator instantiator)
        {
            _prefabs = prefabs;
            _sceneObjects = sceneObjects;
            _instantiator = instantiator;
        }

        public async UniTaskVoid ShowVfx(string vfxId, Vector3 position)
        {
            var prefab = await _prefabs.LoadAsync(vfxId);
            var parent = _sceneObjects.VfxContainer;
            _prefabs.EnsureCanInstantiate(parent);

            var instance = _instantiator.InstantiatePrefab(prefab, position, prefab.transform.rotation, parent);
            Object.Destroy(instance, 1f);
        }
    }
}
