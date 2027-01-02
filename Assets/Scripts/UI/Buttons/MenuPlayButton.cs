using Cysharp.Threading.Tasks;
using Logic.Interfaces.Presenters;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace UI.Buttons
{
    /// <summary>Связывает кнопку меню с командой запуска и блокирует её на время загрузки.</summary>
    [RequireComponent(typeof(Button))]
    public abstract class MenuPlayButton : MonoBehaviour
    {
        private IMainMenuPresenter _presenter;
        private Button _button;

        [Inject]
        private void Construct(IMainMenuPresenter presenter)
        {
            _presenter = presenter;
        }

        protected void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(StartGame);
        }

        protected void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(StartGame);
        }

        /// <summary>Передаёт презентеру команду запуска, соответствующую кнопке.</summary>
        protected abstract UniTask Execute(IMainMenuPresenter presenter);

        private void StartGame()
        {
            StartGameAsync().Forget();
        }

        private async UniTask StartGameAsync()
        {
            if (!_button.IsInteractable())
                return;

            _button.interactable = false;
            try
            {
                await Execute(_presenter);
            }
            finally
            {
                if (_button != null)
                    _button.interactable = true;
            }
        }
    }
}
