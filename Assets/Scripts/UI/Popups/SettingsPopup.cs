using System;
using Logic.Interfaces.Presenters;
using R3;
using Utilities;
using UI.Interfaces.Popups;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UI.Popups
{
    public class SettingsPopup : PopupBase, ISettingsPopup
    {
        [SerializeField, RequiredReference]
        private Button _resumeButton;

        [SerializeField, RequiredReference]
        private Button _menuButton;

        /// <inheritdoc/>
        public IDisposable Bind(Action<ResumeBattle> resume, Action<BackToMenu> toMenu)
        {
            UnityAction resumeClick = () => resume(new ResumeBattle());
            UnityAction menuClick = () => toMenu(new BackToMenu());
            _resumeButton.onClick.AddListener(resumeClick);
            _menuButton.onClick.AddListener(menuClick);
            return Disposable.Create(() =>
            {
                _resumeButton.onClick.RemoveListener(resumeClick);
                _menuButton.onClick.RemoveListener(menuClick);
            });
        }
    }
}
