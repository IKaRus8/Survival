using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Data.Models.Attack;
using UnityEngine;

namespace Logic.Interfaces.Services.Level.Projectiles
{
    /// <summary>Выдаёт и регистрирует снаряд одной атаки.</summary>
    public interface IProjectileFabric
    {
        /// <summary>
        /// Ждёт экземпляр, затем запрашивает актуальные точки выстрела. При отмене или отсутствии
        /// точек возвращает выданный экземпляр в пул. Результат сообщает, зарегистрирован ли выстрел.
        /// </summary>
        UniTask<bool> SpawnAsync(
            RangeAttackModel attackModel,
            Func<(Vector3 Start, Vector3 End)?> getShot,
            CancellationToken cancellationToken);
    }
}
