using System;
using System.Collections.Generic;
using Logic.Interfaces.Unity.Projectiles;

namespace Logic.Interfaces.Providers.Level.Projectiles
{
    /// <summary>Учитывает активации снарядов, доступные для проверки времени жизни и попаданий.</summary>
    public interface IProjectilesProvider
    {
        /// <summary>Снимок активных снарядов для обхода в текущем кадре.</summary>
        IReadOnlyCollection<IProjectile> ActiveProjectiles { get; }

        /// <summary>
        /// Снимает данную активацию с учёта, вызывает переданный обработчик и возвращает снаряд в пул.
        /// При истечении времени жизни обработчик не требуется.
        /// Для завершённой активации возвращает false без вызова обработчика.
        /// </summary>
        bool TryFinish(IProjectile projectile, Action<IProjectile> onHit);
    }
}
