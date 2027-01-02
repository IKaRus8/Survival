using System;
using System.Threading;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Features.Combat.Interfaces;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Enemy;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using R3;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level.Enemy
{
    public class EnemyStatesObserver : IEnemyStatesObserver, IPauseHandler, IDisposable
    {
        private readonly IEnemyProvider _enemyProvider;
        private readonly ICombat _combat;
        private readonly IDisposable _playerDisposable;
        private readonly CancellationTokenSource _lifetime;
        private readonly CancellationToken _lifetimeToken;
        private readonly IBattleRun _battleRun;

        private IDisposable _updateDisposable;
        private IHero _hero;
        private int _attackWindow;
        private bool _paused;
        private bool _disposed;

        /// <summary>Связывает обновление врагов с героем, сценой и текущей попыткой.</summary>
        public EnemyStatesObserver(
            IEnemyProvider enemyProvider, 
            IHeroHolder heroHolder,
            ICombat combat,
            ILifetime sceneLifetime,
            [InjectOptional] IBattleRun battleRun)
        {
            _enemyProvider = enemyProvider;
            _combat = combat;
            _lifetime = CancellationTokenSource.CreateLinkedTokenSource(sceneLifetime.CancellationToken);
            _lifetimeToken = _lifetime.Token;
            _battleRun = battleRun;

            _playerDisposable = heroHolder.HeroRx.Subscribe(OnPlayerCreated);
        }

        public void Pause()
        {
            _paused = true;
            _attackWindow++;
            StopUpdates();
        }

        public void Resume()
        {
            _paused = false;
            StartUpdates();
        }

        protected virtual void OnPlayerCreated(IHero hero)
        {
            _attackWindow++;
            _hero = hero;

            if (CanUpdate)
                StartUpdates();
            else
                StopUpdates();
        }

        private bool IsBattleActive => !_disposed && !_lifetimeToken.IsCancellationRequested &&
            (_battleRun == null || (_battleRun.Phase == BattlePhase.Active && !_battleRun.IsLeaving));

        private bool CanUpdate => IsBattleActive && !_paused && IsAlive(_hero);

        private void StartUpdates()
        {
            if (CanUpdate)
                _updateDisposable ??= Observable.EveryUpdate().Subscribe(EnemyUpdate);
        }

        private void StopUpdates()
        {
            _updateDisposable?.Dispose();
            _updateDisposable = null;
        }

        private void EnemyUpdate(Unit _)
        {
            if (!CanUpdate)
            {
                StopUpdates();
                return;
            }

            foreach (var enemy in _enemyProvider.AliveEnemies)
            {
                if (!IsAlive(enemy) || !enemy.Active)
                    continue;

                var targetModel = GetTargetModel(enemy.Position, _hero);

                var needMove = targetModel.Distance > enemy.EnemyAttackModel.SqrAttackDistance;
                
                if (needMove)
                {
                    MoveEnemy(enemy, targetModel);
                }
                else
                {
                    TryAttack(enemy, targetModel.Target).Forget();
                }
            }
        }

        protected virtual void MoveEnemy(IEnemy enemy, TargetModel targetModel)
        {
            if (enemy.IsAttack)
            {
                return;
            }
            
            var moveOffset = targetModel.Direction 
                             * enemy.Model.MoveSpeed 
                             * Time.deltaTime;

            enemy.Rotate(targetModel.Direction);
            enemy.Move(RandomHelper.GetRandomizedVector(moveOffset, 0.2f));
        }
        
        protected virtual async UniTask TryAttack(IEnemy enemy, IDamageable target)
        {
            var activation = _enemyProvider.GetActivation(enemy);
            if (!CanUpdate || activation == 0 || enemy.IsAttack || !IsAlive(target))
                return;

            var attackWindow = _attackWindow;
            try
            {
                await enemy.AttackPrepare().AttachExternalCancellation(_lifetimeToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!CanFinishAttack(enemy, activation))
                return;

            if (attackWindow == _attackWindow && CanUpdate && IsAlive(target))
                _combat.TryApplyDamage(enemy, activation, target, enemy.EnemyAttackModel.Damage);

            if (CanFinishAttack(enemy, activation))
                enemy.Attack().Forget();
        }

        private bool CanFinishAttack(IEnemy enemy, long activation) =>
            IsBattleActive && _enemyProvider.GetActivation(enemy) == activation;

        /// <summary>Проверяет доступность участника, в том числе после уничтожения компонента Unity.</summary>
        protected static bool IsAlive(IDamageable entity) => entity != null &&
            (entity is not UnityEngine.Object unityObject || unityObject != null) &&
            !entity.IsDead && entity.Health > 0f;

        protected virtual TargetModel GetTargetModel(Vector3 position, IDamageable target)
        {
            var enemyToTargetVector = target.Position - position;
            var sqrDistance = enemyToTargetVector.sqrMagnitude;
            var direction = enemyToTargetVector.normalized;

            return new TargetModel(target, direction, sqrDistance);
        }

        public virtual void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _playerDisposable.Dispose();
            StopUpdates();
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
        
        protected class TargetModel
        {
            public IDamageable Target { get; }
            public Vector3 Direction { get; }
            public float Distance { get; }

            public TargetModel(
                IDamageable target,
                Vector3 direction,
                float distance)
            {
                Target = target;
                Direction = direction;
                Distance = distance;
            }
        }
    }
}
