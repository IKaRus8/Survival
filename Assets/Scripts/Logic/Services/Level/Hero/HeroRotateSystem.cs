using System;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using R3;
using UnityEngine;

namespace Logic.Services.Level.Hero
{
    public class HeroRotateSystem : IDisposable
    {
        private readonly IInput _input;
        private readonly IEnemyProvider _enemies;
        private readonly ReadOnlyReactiveProperty<IHero> _heroRx;
        private readonly ReadOnlyReactiveProperty<IEnemy> _targetRx;
        private readonly IDisposable _updateSubscription;

        /// <summary>Подписывает поворот текущего героя на обновление сцены.</summary>
        public HeroRotateSystem(
            IHeroHolder heroHolder,
            IInput input,
            IPlayerTargetObserver targetProvider,
            IEnemyProvider enemies)
        {
            _input = input;
            _enemies = enemies;
            _heroRx = heroHolder.HeroRx;
            _targetRx = targetProvider.TargetRx;
            _updateSubscription = Observable.EveryUpdate().Subscribe(RotateUpdate);
        }

        private void RotateUpdate(Unit _)
        {
            var hero = _heroRx.CurrentValue;
            if (hero == null || (hero is UnityEngine.Object heroObject && heroObject == null) ||
                hero.IsDead || hero.Health <= 0f)
            {
                return;
            }

            var transform = hero.Transform;
            if (transform == null)
            {
                return;
            }

            var target = _targetRx.CurrentValue;
            if (_enemies.GetActivation(target) == 0)
            {
                hero.Rotate(_input.Direction);
                return;
            }

            var direction = target.Position - transform.position;
            if ((transform.forward - direction.normalized).sqrMagnitude > 0.1f)
            {
                hero.Rotate(direction);
            }
        }

        /// <summary>Останавливает поворот героя при освобождении сцены.</summary>
        public void Dispose() => _updateSubscription.Dispose();
    }
}
