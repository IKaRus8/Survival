using Logic.Interfaces.Presenters;
using TMPro;
using UI.Interfaces.View;
using UnityEngine;

namespace UI.View
{
    public class LevelTimerView : MonoBehaviour, ILevelTimerView
    {
        [SerializeField]
        private TMP_Text _timerText;

        /// <inheritdoc/>
        public void Show(BattleHudSnapshot snapshot)
        {
            _timerText.text = $"{snapshot.RemainingSeconds}";
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }
    }
}
