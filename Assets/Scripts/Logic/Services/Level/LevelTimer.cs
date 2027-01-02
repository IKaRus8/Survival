using System;
using Features.Battle.Interfaces;
using Logic.Interfaces.Services;
using Logic.RuntimeData;
using R3;
using UI.Interfaces.View;
using UnityEngine;

namespace Logic.Services.Level
{
    public class LevelTimer : IDisposable
    {
        private const string LevelTimerId = "timer.level";

        private readonly ITimerService _timerService;
        private readonly IBattleRun _battleRun;
        private readonly IDisposable _subscription;

        public TimerData Timer { get; }

        public LevelTimer(ITimerService timerService, ILevelTimerView levelTimerView, IBattleRun battleRun)
        {
            _timerService = timerService;
            _battleRun = battleRun;

            Timer = _timerService.StartTimer(LevelTimerId, TimeSpan.FromSeconds(_battleRun.Spec.DurationSeconds));
            levelTimerView.Show(Timer);
            _subscription = Timer.IsOverRx.Subscribe(OnTimerFinished);
        }

        private void OnTimerFinished(bool isOver)
        {
            if (isOver)
            {
                _battleRun.ReportTimeExpired(Time.frameCount);
            }
        }

        public void Dispose()
        {
            _subscription.Dispose();
            _timerService.RemoveTimer(Timer);
        }
    }
}
