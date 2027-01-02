using System;
using Features.Battle.Interfaces;
using Logic.Interfaces.Presenters;
using Logic.Services.Level;
using R3;
using UI.Interfaces.View;
using Zenject;

namespace Logic.Presenters
{
    /// <summary>Связывает сценический HUD с отсчётом текущей попытки Survival.</summary>
    public sealed class BattleHudPresenter : IInitializable, IDisposable
    {
        private readonly LevelTimer _timer;
        private readonly Guid _runId;
        private ILevelTimerView _view;
        private IDisposable _subscription;
        private bool _disposed;

        /// <summary>Получает отсчёт, попытку и начальный вид HUD из контекста сцены.</summary>
        public BattleHudPresenter(LevelTimer timer, IBattleRun battleRun, ILevelTimerView view)
        {
            _timer = timer;
            _runId = battleRun.Spec.RunId;
            _view = view;
        }

        void IInitializable.Initialize() => Bind(_view);

        /// <summary>Подключает вид HUD и сразу показывает ему текущий снимок.</summary>
        public void Bind(ILevelTimerView view)
        {
            if (_disposed || (_subscription != null && ReferenceEquals(_view, view)))
                return;

            _subscription?.Dispose();
            _view = view;
            var seconds = _timer.RemainingSecondsRx;
            _subscription = seconds.Skip(1).Subscribe(Show);
            Show(seconds.CurrentValue);
        }

        /// <summary>Освобождает подписку и вид HUD при завершении работы презентера.</summary>
        public void Dispose()
        {
            _disposed = true;
            _subscription?.Dispose();
            _subscription = null;
            _view = null;
        }

        private void Show(int remainingSeconds) => _view.Show(new BattleHudSnapshot(_runId, remainingSeconds));
    }
}
