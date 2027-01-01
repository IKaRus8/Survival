namespace Features.Battle.Data.Models
{
    /// <summary>Причина завершения попытки Survival.</summary>
    public enum BattleOutcome
    {
        /// <summary>Герой пережил кадр истечения времени.</summary>
        Victory,

        /// <summary>Герой погиб до конца кадра истечения времени.</summary>
        Defeat,

        /// <summary>Игрок вышел из активной попытки.</summary>
        Quit
    }
}
