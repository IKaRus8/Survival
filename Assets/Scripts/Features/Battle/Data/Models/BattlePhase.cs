namespace Features.Battle.Data.Models
{
    /// <summary>Фаза попытки Survival.</summary>
    public enum BattlePhase
    {
        /// <summary>Попытка продолжается. В кадре истечения итог ещё может определяться.</summary>
        Active,

        /// <summary>Итог зафиксирован.</summary>
        Finished
    }
}
