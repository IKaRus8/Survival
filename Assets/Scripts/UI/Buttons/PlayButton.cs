using Cysharp.Threading.Tasks;
using Logic.Interfaces.Services.Level;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace UI.Buttons
{
    [RequireComponent(typeof(Button))]
    public class PlayButton : MonoBehaviour
    {
        private Button _button;
        private ILevelLoader _levelLoader;

        [Inject]
        public void Construct(ILevelLoader levelLoader)
        {
            _levelLoader = levelLoader;
        }

        public void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(StartGame);
        }

        private void StartGame()
        {
            StartGameAsync().Forget();
        }

        private async UniTask StartGameAsync()
        {
            _button.interactable = false;
            try
            {
                await _levelLoader.LoadLevel();
            }
            finally
            {
                if (_button != null)
                {
                    _button.interactable = true;
                }
            }
        }
    }
}
