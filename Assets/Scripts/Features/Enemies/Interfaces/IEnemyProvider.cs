using System.Collections.Generic;
using Logic.Interfaces.Unity.Enemy;

namespace Logic.Interfaces.Providers.Level.Enemies
{
    /// <summary>Даёт доступ к живым активным врагам игровой сцены.</summary>
    public interface IEnemyProvider
    {
        /// <summary>Снимок зарегистрированных живых активных врагов.</summary>
        IReadOnlyCollection<IEnemy> AliveEnemies { get; }

        /// <summary>Количество зарегистрированных живых активных врагов.</summary>
        int AliveEnemyCount { get; }

        /// <summary>Возвращает положительный идентификатор текущей жизни врага или 0, если она недоступна.</summary>
        long GetActivation(IEnemy enemy);
    }
}
