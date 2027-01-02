using Cysharp.Threading.Tasks;
using Logic.Interfaces.Presenters;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;

namespace Logic.Presenters
{
    /// <summary>Передаёт команды запуска из меню владельцам переходов.</summary>
    public class MainMenuPresenter : IMainMenuPresenter
    {
        private readonly ILevelLoader _levelLoader;
        private readonly ISceneLoader _sceneLoader;

        public MainMenuPresenter(ILevelLoader levelLoader, ISceneLoader sceneLoader)
        {
            _levelLoader = levelLoader;
            _sceneLoader = sceneLoader;
        }

        /// <inheritdoc/>
        public UniTask Execute(StartSurvivalCommand command) => _levelLoader.LoadLevel();

        /// <inheritdoc/>
        public UniTask Execute(StartDefendCommand command) => _sceneLoader.LoadDefendLevelSceneAsync();
    }
}
