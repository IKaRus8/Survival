using System;
using Features.Battle.Data.Models;
using UI.Interfaces.Popups;
using UnityEngine;
using UnityEngine.UI;

namespace UI.Popups
{
    public class GameEndedPopup : PopupBase, IGameEndedPopup
    {
        [SerializeField]
        private Button _menuButton;

        private Action _backToMenu;

        /// <summary>Итог, для которого было открыто окно Survival.</summary>
        public BattleResult Result { get; private set; }

        /// <inheritdoc/>
        public void Bind(BattleResult result, Action backToMenu)
        {
            Result = result;
            _backToMenu = backToMenu;
        }

        private void Awake()
        {
            _menuButton.onClick.AddListener(BackToMenu);
        }

        private void BackToMenu()
        {
            _backToMenu?.Invoke();
        }
    }
}
