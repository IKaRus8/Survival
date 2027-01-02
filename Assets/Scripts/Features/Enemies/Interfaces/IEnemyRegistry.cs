using System.Collections.Generic;
using Logic.Interfaces.Unity.Enemy;
using UnityEngine;

namespace Features.Enemies.Interfaces
{
    /// <summary>Управляет регистрацией и завершением жизни врагов игровой сцены.</summary>
    public interface IEnemyRegistry
    {
        /// <summary>Регистрирует готового к бою врага и назначает новый идентификатор жизни.</summary>
        bool TryRegister(IEnemy enemy);

        /// <summary>Находит врага указанного вида, завершившего анимацию смерти и готового к повторному появлению.</summary>
        IEnemy FindReusable(string id);

        /// <summary>Возвращает зарегистрированных врагов с исчерпанным здоровьем, ожидающих обработки смерти.</summary>
        IReadOnlyCollection<IEnemy> GetPendingDeaths();

        /// <summary>Запускает смерть зарегистрированного врага и однократно подтверждает её вместе с позицией гибели.</summary>
        bool TryConfirmDeath(IEnemy enemy, out Vector3 position);
    }
}
