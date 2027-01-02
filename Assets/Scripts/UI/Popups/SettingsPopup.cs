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

        private Action _resume;
        private Action _toMenu;

        /// <inheritdoc/>
        public void Bind(Action resume, Action toMenu)
        {
            _resume = resume;
            _toMenu = toMenu;
        }

        private void Awake()
        {
            _resumeButton.onClick.AddListener(() => _resume?.Invoke());
            _menuButton.onClick.AddListener(() => _toMenu?.Invoke());
        }
    }
}
