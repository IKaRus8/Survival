using Cysharp.Threading.Tasks;
using Logic.Interfaces.Presenters;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace UI.Buttons
{
    [RequireComponent(typeof(Button))]
    public class SettingsButton : MonoBehaviour
    {
        [Inject]
        private readonly ISettingsPopupPresenter _popupPresenter;

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(ShowSettingsPopup);
        }

        private void OnDestroy()
        {
            _button.onClick.RemoveListener(ShowSettingsPopup);
        }

        private void ShowSettingsPopup()
        {
            _popupPresenter.Open(new OpenSettings()).Forget();
        }
    }
}
