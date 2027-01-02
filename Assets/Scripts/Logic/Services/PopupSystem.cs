using System;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using UnityEngine;
using Zenject;

namespace Logic.Services
{
    public class PopupSystem : IPopupSystem
    {
        private readonly IAssetService _assetService;
        private readonly IInstantiator _instantiator;

        public PopupSystem(
            IAssetService assetService,
            IInstantiator instantiator)
        {
            _assetService = assetService;
            _instantiator = instantiator;
        }

        /// <inheritdoc/>
        public async UniTask<T> ShowPopup<T>(string key, Func<bool> canShow = null)
        {
            var popupContainer = IBaseSceneObjectContainer.PopupContainer;
            if (popupContainer == null || canShow?.Invoke() == false)
            {
                return default;
            }

            var popupPrefab = await _assetService.LoadAssetAsync<GameObject>(key);
            if (popupContainer == null || !popupContainer.gameObject.scene.isLoaded ||
                popupContainer != IBaseSceneObjectContainer.PopupContainer || canShow?.Invoke() == false)
            {
                return default;
            }

            return _instantiator.InstantiatePrefabForComponent<T>(popupPrefab, popupContainer);
        }
    }
}
