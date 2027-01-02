using UnityEngine;

namespace Logic.Services.Level.Enemy
{
    /// <summary>Факт подтверждённой смерти врага в текущей сцене.</summary>
    public readonly struct EnemyDied
    {
        /// <summary>Позиция врага на момент смерти.</summary>
        public Vector3 Position { get; }

        /// <summary>Сохраняет позицию врага для независимых обработчиков.</summary>
        public EnemyDied(Vector3 position)
        {
            Position = position;
        }
    }
}
