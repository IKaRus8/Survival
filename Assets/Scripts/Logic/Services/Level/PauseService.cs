using System.Collections.Generic;
using Core.ResourceLoader.Interfaces;
using Features.Battle.Interfaces;
using Logic.Interfaces.Services.Level;
using Zenject;

namespace Logic.Services.Level
{
    /// <summary>Управляет паузой обработчиков текущей игровой сцены.</summary>
    public class PauseService : IPauseService
    {
        private readonly IEnumerable<IPauseHandler> _handlers;
        private readonly ILifetime _lifetime;
        private readonly IBattleRun _battleRun;
        private bool _paused;

        /// <summary>Получает сценические обработчики и попытку Survival, если она есть.</summary>
        public PauseService(IEnumerable<IPauseHandler> handlers, ILifetime lifetime, [InjectOptional] IBattleRun battleRun)
        {
            _handlers = handlers;
            _lifetime = lifetime;
            _battleRun = battleRun;
        }

        /// <inheritdoc/>
        public void Pause()
        {
            if (_paused || !_lifetime.IsOngoing)
                return;

            _paused = true;
            foreach (var handler in _handlers)
            {
                handler.Pause();
            }
        }

        /// <inheritdoc/>
        public void Resume()
        {
            if (!_paused || !_lifetime.IsOngoing || _battleRun?.CanPause == false)
                return;

            _paused = false;
            foreach (var handler in _handlers)
            {
                handler.Resume();
            }
        }
    }
}
