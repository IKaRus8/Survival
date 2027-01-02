using System;
using System.Threading;
using Core.Events.Interfaces;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Models.Attack;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Projectiles;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using R3;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level.Hero
{
    /// <summary>Выполняет автоматическую атаку текущего героя в игровой сцене.</summary>
    public sealed class HeroAttackService : IPauseHandler, IDisposable
    {
        private readonly ReadOnlyReactiveProperty<IHero> _heroRx;
        private readonly ReadOnlyReactiveProperty<IEnemy> _targetRx;
        private readonly IProjectileFabric _projectileFabric;
        private readonly IEnemyProvider _enemies;
        private readonly IBattleRun _battleRun;
        private readonly CancellationToken _sceneToken;
        private readonly IDisposable _heroSubscription;
        private readonly IDisposable _targetSubscription;
        private readonly IDisposable _battleSubscription;
        private CancellationTokenSource _pendingAttack;
        private bool _paused;
        private bool _disposed;

        /// <summary>Связывает героя, цель и завершение сценической попытки с одним циклом атаки.</summary>
        public HeroAttackService(
            IHeroHolder heroHolder,
            IPlayerTargetObserver targetProvider,
            IProjectileFabric projectileFabric,
            ILifetime sceneLifetime,
            IEventBus eventBus,
            [InjectOptional] IBattleRun battleRun,
            IEnemyProvider enemies)
        {
            _heroRx = heroHolder.HeroRx;
            _targetRx = targetProvider.TargetRx;
            _projectileFabric = projectileFabric;
            _enemies = enemies;
            _battleRun = battleRun;
            _sceneToken = sceneLifetime.CancellationToken;
            _heroSubscription = _heroRx.Subscribe(_ => CancelPendingAttack());
            _targetSubscription = _targetRx.Subscribe(_ => CancelPendingAttack());
            if (_battleRun != null)
            {
                _battleSubscription = eventBus.Subscribe<BattleResult>(_ => CancelPendingAttack(), sceneLifetime);
            }

            RunAsync().Forget();
        }

        /// <summary>Ставит цикл на паузу и отменяет текущую выдачу.</summary>
        public void Pause()
        {
            _paused = true;
            CancelPendingAttack();
        }

        /// <summary>Возвращает возможность новой атаки в действующей попытке.</summary>
        public void Resume()
        {
            _paused = false;
        }

        private bool IsBattleActive => _battleRun == null ||
            (_battleRun.Phase == BattlePhase.Active && !_battleRun.IsLeaving);

        private async UniTask RunAsync()
        {
            try
            {
                while (!_disposed && IsBattleActive)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, _sceneToken);
                    if (_disposed)
                    {
                        break;
                    }

                    var hero = _heroRx.CurrentValue;
                    var target = _targetRx.CurrentValue;
                    var activation = _enemies.GetActivation(target);
                    if (CanAttack(hero, target, activation) && hero.HeroAttackModel is RangeAttackModel attackModel)
                    {
                        await AttackAsync(hero, target, activation, attackModel);
                    }
                }
            }
            catch (OperationCanceledException) when (_sceneToken.IsCancellationRequested)
            {
            }
        }

        private async UniTask AttackAsync(IHero hero, IEnemy target, long activation, RangeAttackModel attackModel)
        {
            using var request = CancellationTokenSource.CreateLinkedTokenSource(_sceneToken);
            _pendingAttack = request;
            var token = request.Token;
            try
            {
                await hero.AttackPrepare();
                if (token.IsCancellationRequested || !CanAttack(hero, target, activation))
                {
                    return;
                }

                var fired = await _projectileFabric.SpawnAsync(attackModel, GetShot, token);
                if (fired && !token.IsCancellationRequested && CanAttack(hero, target, activation))
                {
                    await hero.Attack();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                _pendingAttack = null;
            }

            (Vector3, Vector3)? GetShot()
            {
                return !token.IsCancellationRequested && CanAttack(hero, target, activation)
                    ? (hero.WeaponShootPoint.position, target.Position)
                    : null;
            }
        }

        private bool CanAttack(IHero hero, IEnemy target, long activation)
        {
            return !_disposed && !_paused && IsBattleActive
                && hero != null && ReferenceEquals(_heroRx.CurrentValue, hero)
                && (hero is not UnityEngine.Object heroObject || heroObject != null)
                && !hero.IsDead && hero.WeaponShootPoint != null
                && target != null && ReferenceEquals(_targetRx.CurrentValue, target)
                && activation > 0 && _enemies.GetActivation(target) == activation;
        }

        private void CancelPendingAttack() => _pendingAttack?.Cancel();

        /// <summary>Отменяет текущую атаку и освобождает подписки сцены.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _heroSubscription.Dispose();
            _targetSubscription.Dispose();
            _battleSubscription?.Dispose();
            CancelPendingAttack();
        }
    }
}
