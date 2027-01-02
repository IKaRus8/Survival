using System;

namespace Logic.Interfaces.Presenters
{
    /// <summary>Неизменяемый снимок времени для HUD попытки Survival.</summary>
    public readonly struct BattleHudSnapshot
    {
        /// <summary>Идентификатор попытки, которой принадлежит отсчёт.</summary>
        public Guid RunId { get; }

        /// <summary>Остаток времени в целых секундах, округлённых вверх.</summary>
        public int RemainingSeconds { get; }

        /// <summary>Фиксирует попытку и отображаемый остаток времени.</summary>
        public BattleHudSnapshot(Guid runId, int remainingSeconds)
        {
            RunId = runId;
            RemainingSeconds = remainingSeconds;
        }
    }
}
