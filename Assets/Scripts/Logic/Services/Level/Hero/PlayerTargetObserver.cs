using System;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using R3;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level.Hero
{
    public class PlayerTargetObserver : IPlayerTargetObserver, IDisposable
    {
        internal const float MaxTargetSqrDistance = 80f;
        
        private readonly IEnemyProvider _enemyProvider;
        private readonly IBattleRun _battleRun;
        private readonly IDisposable _heroDisposable;
        private readonly ReactiveProperty<IEnemy> _target = new();
        
        private IDisposable _updateDisposable;
        private IHero _hero;
        private long _targetActivation;

        /// <inheritdoc/>
        public ReadOnlyReactiveProperty<IEnemy> TargetRx => _target;

        /// <summary>Следит за текущим героем и живыми активациями врагов его сцены.</summary>
        public PlayerTargetObserver(
            IEnemyProvider enemyProvider,
            IHeroHolder heroHolder,
            [InjectOptional] IBattleRun battleRun = null)
        {
            _enemyProvider = enemyProvider;
            _battleRun = battleRun;
            _heroDisposable = heroHolder.HeroRx.Subscribe(OnHeroChanged);
        }

        private void OnHeroChanged(IHero hero)
        {
            StopUpdates();
            _hero = hero;
            if (CanSelectTarget)
                _updateDisposable = Observable.Interval(TimeSpan.FromSeconds(0.3f))
                    .Subscribe(_ => FindNearestAliveTarget());
        }

        private bool CanSelectTarget =>
            (_battleRun == null || (_battleRun.Phase == BattlePhase.Active && !_battleRun.IsLeaving)) &&
            _hero != null && (_hero is not UnityEngine.Object heroObject || heroObject != null) &&
            !_hero.IsDead && _hero.Health > 0f && _hero.Transform != null;

        private void FindNearestAliveTarget()
        {
            if (!CanSelectTarget)
            {
                StopUpdates();
                return;
            }

            var playerPosition = _hero.Transform.position;
            var current = _target.Value;
            var currentActivation = _enemyProvider.GetActivation(current);
            if (currentActivation > 0 && currentActivation == _targetActivation &&
                (playerPosition - current.Position).sqrMagnitude < MaxTargetSqrDistance)
                return;

            var minDistance = MaxTargetSqrDistance;
            IEnemy nearestEnemy = null;
            var nearestActivation = 0L;

            foreach (var enemy in _enemyProvider.AliveEnemies)
            {
                var activation = _enemyProvider.GetActivation(enemy);
                if (activation <= 0)
                    continue;

                var distance = (playerPosition - enemy.Position).sqrMagnitude;
                if (distance > minDistance)
                    continue;

                minDistance = distance;
                nearestEnemy = enemy;
                nearestActivation = activation;
            }

            if (ReferenceEquals(current, nearestEnemy) && currentActivation != _targetActivation)
                _target.Value = null;

            _targetActivation = nearestActivation;
            _target.Value = nearestEnemy;
        }

        private void StopUpdates()
        {
            _updateDisposable?.Dispose();
            _updateDisposable = null;
            _targetActivation = 0;
            _target.Value = null;
        }

        public void Dispose()
        {
            _heroDisposable.Dispose();
            StopUpdates();
            _target.Dispose();
        }
    }
}
