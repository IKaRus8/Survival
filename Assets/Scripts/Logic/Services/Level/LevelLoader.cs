using System;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Features.Levels.Data.Models;
using Features.Levels.Interfaces;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;

namespace Logic.Services.Level
{
    public class LevelLoader : ILevelLoader, ILevelRunSpecSource
    {
        private const int SurvivalDurationSeconds = 120;

        private readonly ISceneLoader _sceneLoader;
        private LevelRunSpec _pendingSpec;
        private bool _loading;

        public LevelLoader(ISceneLoader sceneLoader)
        {
            _sceneLoader = sceneLoader;
        }

        /// <inheritdoc/>
        public async UniTask LoadLevel()
        {
            if (_loading)
            {
                return;
            }

            _loading = true;
            try
            {
                _pendingSpec = new LevelRunSpec(Constants.Scenes.SurvivalLevelScene, SurvivalDurationSeconds);
                await _sceneLoader.LoadSceneAsync(_pendingSpec.LevelKey);
            }
            finally
            {
                _pendingSpec = null;
                _loading = false;
            }
        }

        /// <inheritdoc/>
        public LevelRunSpec TakeSpec()
        {
            var spec = _pendingSpec ?? throw new InvalidOperationException("Нет ожидающей спецификации Survival.");
            _pendingSpec = null;
            return spec;
        }
    }
}
