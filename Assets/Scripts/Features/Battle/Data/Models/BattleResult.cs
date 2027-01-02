using System;

namespace Features.Battle.Data.Models
{
    /// <summary>Неизменяемый итог конкретной попытки Survival.</summary>
    public sealed class BattleResult
    {
        /// <summary>Идентификатор завершённой попытки.</summary>
        public Guid RunId { get; }

        /// <summary>Причина завершения.</summary>
        public BattleOutcome Outcome { get; }

        internal BattleResult(Guid runId, BattleOutcome outcome)
        {
            RunId = runId;
            Outcome = outcome;
        }
    }
}
