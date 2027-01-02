using UnityEngine;

namespace Logic.Interfaces.Unity.Projectiles
{
    /// <summary>Данные отдельной активации снаряда до её завершения.</summary>
    public interface IProjectile
    {
        /// <summary>Количество урона при попадании.</summary>
        float Damage { get; }

        /// <summary>Текущая позиция в мировых координатах.</summary>
        Vector3 Position { get; }

        /// <summary>Идентификатор эффекта попадания.</summary>
        string DestroyVfxId { get; }

        /// <summary>Истекло время жизни активации либо её уже завершили.</summary>
        bool IsExpired { get; }
    }
}
