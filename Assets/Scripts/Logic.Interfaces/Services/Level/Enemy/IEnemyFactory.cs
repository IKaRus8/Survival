using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Logic.Interfaces.Services.Level.Enemy
{
    /// <summary>Создаёт и регистрирует врага в текущей игровой сцене.</summary>
    public interface IEnemyFactory
    {
        /// <summary>После загрузки запрашивает позицию и создаёт врага, если позиция есть и вызов ещё актуален.</summary>
        UniTask CreateAsync(string id, Func<Vector3?> getPosition, CancellationToken cancellationToken);
    }
}
