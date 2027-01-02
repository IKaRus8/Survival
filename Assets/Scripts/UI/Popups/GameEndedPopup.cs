using System;
using Features.Battle.Data.Models;
using Logic.Interfaces.Presenters;
using R3;
using TMPro;
using UI.Interfaces.Popups;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace UI.Popups
{
    public class GameEndedPopup : PopupBase, IGameEndedPopup
    {
        [SerializeField]
        private Button _menuButton;

        [SerializeField]
        private TMP_Text _title;

        /// <summary>Итог, для которого было открыто окно Survival.</summary>
        public BattleResult Result { get; private set; }

        /// <inheritdoc/>
        public IDisposable Bind(ShowBattleResult command, Action<BackToMenu> backToMenu)
        {
            Result = command.Result;
            _title.text = Result?.Outcome switch
            {
                BattleOutcome.Victory => "Victory",
                BattleOutcome.Defeat => "Defeat",
                _ => "Game over"
            };
            UnityAction menuClick = () => backToMenu(new BackToMenu());
            _menuButton.onClick.AddListener(menuClick);
            return Disposable.Create(() => _menuButton.onClick.RemoveListener(menuClick));
        }
    }
}
