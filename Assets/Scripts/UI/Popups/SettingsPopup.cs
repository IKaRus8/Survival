using System;
using Utilities;
using UI.Interfaces.Popups;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popups
{
    public class SettingsPopup : PopupBase, ISettingsPopup
    {
        [SerializeField, RequiredReference]
        private Button _resumeButton;

        [SerializeField, RequiredReference]
        private Button _menuButton;

        private Action _toMenu;
        private Func<bool> _canClose;

        /// <inheritdoc/>
        public void Bind(Action resume, Action toMenu, Func<bool> canClose)
        {
            OnClose += resume;
            _toMenu = toMenu;
            _canClose = canClose;
        }

        private void Awake()
        {
            _resumeButton.onClick.AddListener(Resume);
            _menuButton.onClick.AddListener(ToMenu);
        }

        private void Resume()
        {
            if (_canClose?.Invoke() != false)
            {
                Close();
            }
        }

        private void ToMenu()
        {
            _toMenu?.Invoke();
        }
    }
}
