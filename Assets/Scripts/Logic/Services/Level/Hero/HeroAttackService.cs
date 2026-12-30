using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Projectiles;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using R3;
using UnityEngine;

namespace Logic.Services.Level.Hero
{
    public class HeroAttackService : IPauseHandler, IDisposable
    {
        private readonly ReactiveProperty<IEnemy> _targetRx;
        private readonly IProjectileFabric _projectileFabric;
        private readonly IDisposable _heroDisposable;
        private CancellationTokenSource _cancellationTokenSource;
        private bool _disposed;

        private Transform _shotPoint;
        private IHero _hero;

        public HeroAttackService(
            IHeroHolder heroHolder,
            IPlayerTargetObserver targetProvider,
            IProjectileFabric projectileFabric)
        {
            _projectileFabric = projectileFabric;
            _cancellationTokenSource = new CancellationTokenSource();
            
            _targetRx = targetProvider.TargetRx;
            
            _heroDisposable = heroHolder.HeroRx.Subscribe(OnPlayerCreated);
        }

        public void Pause()
        {
            if(!_cancellationTokenSource.IsCancellationRequested)
            {
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
            }
        }

        public void Resume()
        {
            if (_disposed)
                return;

            _cancellationTokenSource = new CancellationTokenSource();

            var token = _cancellationTokenSource.Token;
            
            AttackProcess(token).Forget();
        }

        private void OnPlayerCreated(IHero hero)
        {
            if (hero == null)
            {
                Pause();
                
                return;
            }

            _hero = hero;
            _shotPoint = hero.WeaponShootPoint;
            
            Resume();
        }

        private async UniTaskVoid AttackProcess(CancellationToken cancellationToken)
        {
            try
            {
                while (!_disposed && !cancellationToken.IsCancellationRequested)
                {
                    if (!CanAttack())
                    {
                        await UniTask.Yield();
                        continue;
                    }

                    await Attack();
                }
            }
            catch (OperationCanceledException exception) when (exception.CancellationToken.IsCancellationRequested)
            {
            }
        }

        private async UniTask Attack()
        {
            var target = _targetRx.Value;
            
            await _hero.AttackPrepare();

            if (_disposed || _targetRx.Value == null
                || _targetRx.Value != target)
            {
                return;
            }
            
            // Запуск анимации выстрела или снаряда
            _projectileFabric
                .From(_shotPoint.position)
                .To(_targetRx.Value.Position)
                .WithAttackModel(_hero.HeroAttackModel)
                .SpawnAsync()
                .Forget();

            // Выполнение атаки
            await _hero.Attack();
        }

        private bool CanAttack()
        {
            return _targetRx.Value != null 
                   && !_targetRx.Value.IsDead;
        }
        
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _heroDisposable?.Dispose();
            Pause();
        }
    }
}