using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Logic.Unity.Enemy;

namespace Logic.Services.Level.Attack
{
    public class EnemyAttackProcessView
    {
        private readonly TimeSpan _delay;
        private readonly EnemyViewController _viewController;

        public EnemyAttackProcessView(TimeSpan delay, EnemyViewController viewController)
        {
            _delay = delay;
            _viewController = viewController;
        }

        /// <summary>Ожидает визуальное завершение текущего удара до отмены атаки врагом.</summary>
        public UniTask Attack(CancellationToken cancellationToken) => _viewController != null
            ? _viewController.PostAttack((float)_delay.TotalSeconds, cancellationToken)
            : UniTask.CompletedTask;
    }
}
