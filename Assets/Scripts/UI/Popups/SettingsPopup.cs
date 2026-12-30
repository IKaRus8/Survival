using Cysharp.Threading.Tasks;
using Logic.Interfaces.Services;
using Utilities;
using UI.Interfaces.Popups;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace UI.Popups
{
    public class SettingsPopup : PopupBase, ISettingsPopup
    {
        [SerializeField, RequiredReference]
        private Button _resumeButton;
        
        [SerializeField, RequiredReference]
        private Button _menuButton;

        private ISceneLoader _sceneLoader;

        [Inject]
        private void Construct(ISceneLoader sceneLoader)
        {
            _sceneLoader = sceneLoader;
        }
        
        private void Awake()
        {
            _resumeButton.onClick.AddListener(Resume);
            _menuButton.onClick.AddListener(ToMenu);
        }

        private void Resume()
        {
            Close();
        }

        private void ToMenu()
        {
            _sceneLoader.LoadMenuSceneAsync().Forget();
        }
    }
}