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
        public void Show(int secondsRemaining)
        {
            _timerText.text = $"{secondsRemaining}";
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }
    }
}
