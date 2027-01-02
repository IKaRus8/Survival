using System;
using Core.Events.Interfaces;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Features.Levels.Data.Models;
using Features.Levels.Interfaces;
using UnityEngine;
using Zenject;

namespace Features.Battle.Services
{
    /// <inheritdoc cref="IBattleRun"/>
    public sealed class BattleRun : IBattleRun, ITickable, IDisposable
    {
        private readonly IEventBus _events;
        private int? _expiryFrame;

        /// <inheritdoc/>
        public LevelRunSpec Spec { get; }

        /// <inheritdoc/>
        public BattlePhase Phase => Result == null ? BattlePhase.Active : BattlePhase.Finished;

        /// <inheritdoc/>
        public BattleResult Result { get; private set; }

        /// <inheritdoc/>
        public bool IsLeaving { get; private set; }

        /// <inheritdoc/>
        public bool CanPause => Phase == BattlePhase.Active && !IsLeaving && !_expiryFrame.HasValue;

        /// <summary>Забирает параметры попытки при сборке сцены.</summary>
        public BattleRun(ILevelRunSpecSource specSource, IEventBus events)
        {
            Spec = specSource.TakeSpec();
            _events = events;
        }

        /// <inheritdoc/>
        public void ReportTimeExpired(int frame)
        {
            if (CanPause)
            {
                _expiryFrame = frame;
            }
        }

        /// <inheritdoc/>
        public void ReportHeroDeath(int frame)
        {
            // Удар следующего кадра может прийти до первого тика Zenject в этом кадре.
            Finish(IsAfterExpiryFrame(frame) ? BattleOutcome.Victory : BattleOutcome.Defeat);
        }

        /// <inheritdoc/>
        public void RequestExit()
        {
            IsLeaving = true;
            Finish(BattleOutcome.Quit);
        }

        void ITickable.Tick()
        {
            AdvanceFrame(Time.frameCount);
        }

        /// <summary>Подтверждает победу после смены кадра, если попытка ещё активна.</summary>
        public void AdvanceFrame(int frame)
        {
            if (IsAfterExpiryFrame(frame))
            {
                Finish(BattleOutcome.Victory);
            }
        }

        /// <summary>Фиксирует уход при выгрузке сцены без публикации события.</summary>
        public void Dispose()
        {
            IsLeaving = true;
            Result ??= new BattleResult(Spec.RunId, BattleOutcome.Quit);
        }

        private bool IsAfterExpiryFrame(int frame)
        {
            return _expiryFrame.HasValue && frame > _expiryFrame.Value;
        }

        private void Finish(BattleOutcome outcome)
        {
            if (Result != null)
            {
                return;
            }

            Result = new BattleResult(Spec.RunId, outcome);
            _events.Publish(Result);
        }
    }
}
