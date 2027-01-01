using System;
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
        public event Action<BattleResult> BattleFinished;

        /// <summary>Забирает параметры попытки при сборке сцены.</summary>
        public BattleRun(ILevelRunSpecSource specSource)
        {
            Spec = specSource.TakeSpec();
        }

        /// <inheritdoc/>
        public void ReportTimeExpired(int frame)
        {
            if (Phase == BattlePhase.Active && !_expiryFrame.HasValue)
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

        /// <summary>Завершает жизнь попытки и освобождает её подписчиков.</summary>
        public void Dispose()
        {
            BattleFinished = null;
            RequestExit();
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
            BattleFinished?.Invoke(Result);
        }
    }
}
