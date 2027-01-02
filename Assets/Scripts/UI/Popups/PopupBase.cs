using System;
using Core.ScreenManager.Interfaces;
using R3;
using UnityEngine;

namespace UI.Popups
{
    public abstract class PopupBase : MonoBehaviour, IBaseScreen
    {
        private Action _closed;

        /// <inheritdoc/>
        public IDisposable SubscribeClose(Action handler)
        {
            _closed += handler;
            return Disposable.Create(() => _closed -= handler);
        }

        /// <inheritdoc/>
        public void Close()
        {
            var closed = _closed;
            _closed = null;
            closed?.Invoke();
        }
    }
}
