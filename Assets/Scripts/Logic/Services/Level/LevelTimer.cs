using System;
using Features.Battle.Interfaces;
using Logic.Interfaces.Services.Level;
using UI.Interfaces.View;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level
{
    /// <summary>Считает активное время одной попытки Survival и обновляет её HUD.</summary>
    public sealed class LevelTimer : ITickable, IPauseHandler, IDisposable
    {
        private readonly ILevelTimerView _view;
        private readonly IBattleRun _battleRun;
        private readonly Func<double> _readTime;
        private double _resumedAt;
        private double _remainingAtResume;
        private bool _paused;
        private bool _disposed;

        /// <summary>Точный остаток активного времени на момент последнего обновления отсчёта.</summary>
        public double RemainingSeconds { get; private set; }

        /// <summary>Запускает отсчёт по спецификации попытки, используя монотонное время в секундах.</summary>
        public LevelTimer(ILevelTimerView view, IBattleRun battleRun, [InjectOptional] Func<double> readTime = null)
        {
            _view = view;
            _battleRun = battleRun;
            _readTime = readTime ?? ReadUnityTime;
            _resumedAt = _readTime();
            RemainingSeconds = _remainingAtResume = battleRun.Spec.DurationSeconds;
            _view.Show(battleRun.Spec.DurationSeconds);
        }

        void ITickable.Tick()
        {
            if (!_paused && CanCount)
                UpdateRemainingTime();
        }

        /// <summary>Фиксирует дробный остаток к моменту запроса паузы.</summary>
        public void Pause()
        {
            if (_paused || !CanCount)
                return;

            _paused = true;
            UpdateRemainingTime();
        }

        /// <summary>Возобновляет активный отсчёт с сохранённого остатка.</summary>
        public void Resume()
        {
            if (!_paused || !CanCount)
                return;

            _resumedAt = _readTime();
            _remainingAtResume = RemainingSeconds;
            _paused = false;
        }

        /// <summary>Окончательно останавливает отсчёт при выгрузке сцены.</summary>
        public void Dispose()
        {
            _disposed = true;
        }

        private bool CanCount => !_disposed && RemainingSeconds > 0 && _battleRun.CanPause;

        private void UpdateRemainingTime()
        {
            var previousSeconds = (int)Math.Ceiling(RemainingSeconds);
            RemainingSeconds = Math.Max(0, _remainingAtResume - (_readTime() - _resumedAt));
            if (RemainingSeconds == 0)
                _battleRun.ReportTimeExpired(Time.frameCount);

            var seconds = (int)Math.Ceiling(RemainingSeconds);
            if (seconds != previousSeconds)
                _view.Show(seconds);
        }

        private static double ReadUnityTime() => Time.realtimeSinceStartupAsDouble;
    }
}
