using System;
using Features.Battle.Interfaces;
using Logic.Interfaces.Services.Level;
using R3;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level
{
    /// <summary>Считает активное время одной попытки Survival.</summary>
    public sealed class LevelTimer : ITickable, IPauseHandler, IDisposable
    {
        private readonly IBattleRun _battleRun;
        private readonly Func<double> _readTime;
        private readonly ReactiveProperty<int> _remainingSeconds;
        private double _resumedAt;
        private double _remainingAtResume;
        private bool _paused;
        private bool _disposed;

        /// <summary>Точный остаток активного времени на момент последнего обновления отсчёта.</summary>
        public double RemainingSeconds { get; private set; }

        /// <summary>Текущий остаток, округлённый вверх до целых секунд, и его изменения.</summary>
        public ReadOnlyReactiveProperty<int> RemainingSecondsRx => _remainingSeconds;

        /// <summary>Запускает отсчёт по спецификации попытки, используя монотонное время в секундах.</summary>
        public LevelTimer(IBattleRun battleRun, [InjectOptional] Func<double> readTime = null)
        {
            _battleRun = battleRun;
            _readTime = readTime ?? ReadUnityTime;
            _resumedAt = _readTime();
            RemainingSeconds = _remainingAtResume = battleRun.Spec.DurationSeconds;
            _remainingSeconds = new ReactiveProperty<int>(battleRun.Spec.DurationSeconds);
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
            if (_disposed)
                return;

            _disposed = true;
            _remainingSeconds.Dispose();
        }

        private bool CanCount => !_disposed && RemainingSeconds > 0 && _battleRun.CanPause;

        private void UpdateRemainingTime()
        {
            RemainingSeconds = Math.Max(0, _remainingAtResume - (_readTime() - _resumedAt));
            if (RemainingSeconds == 0)
                _battleRun.ReportTimeExpired(Time.frameCount);

            _remainingSeconds.Value = (int)Math.Ceiling(RemainingSeconds);
        }

        private static double ReadUnityTime() => Time.realtimeSinceStartupAsDouble;
    }
}
