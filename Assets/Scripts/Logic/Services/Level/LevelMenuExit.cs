using Cysharp.Threading.Tasks;
using Features.Battle.Interfaces;
using Logic.Interfaces.Services;
using Zenject;

namespace Logic.Services.Level
{
    /// <summary>Координирует переход из игровой сцены в меню.</summary>
    public sealed class LevelMenuExit
    {
        private readonly ISceneLoader _sceneLoader;
        private readonly IBattleRun _battleRun;
        private bool _menuLoadRequested;

        /// <summary>Связывает загрузку меню с попыткой, если она есть в текущей сцене.</summary>
        public LevelMenuExit(ISceneLoader sceneLoader, [InjectOptional] IBattleRun battleRun)
        {
            _sceneLoader = sceneLoader;
            _battleRun = battleRun;
        }

        /// <summary>Запускает единственную загрузку меню. После ошибки допускает повтор.</summary>
        public async UniTask LoadMenuAsync()
        {
            if (_menuLoadRequested)
            {
                return;
            }

            _menuLoadRequested = true;
            try
            {
                _battleRun?.RequestExit();
                await _sceneLoader.LoadMenuSceneAsync();
            }
            catch
            {
                _menuLoadRequested = false;
                throw;
            }
        }
    }
}
