using Features.Battle.Data.Models;

namespace Logic.Interfaces.Presenters
{
    /// <summary>Запрашивает показ зафиксированного итога боя.</summary>
    public readonly struct ShowBattleResult
    {
        /// <summary>Итог текущей попытки Survival. Для Defend равен null.</summary>
        public BattleResult Result { get; }

        /// <summary>Создаёт команду показа для переданного итога.</summary>
        public ShowBattleResult(BattleResult result)
        {
            Result = result;
        }
    }
}
