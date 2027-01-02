using Core.ResourceLoader.Interfaces;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Features.Combat.Interfaces;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity;
using Logic.Interfaces.Unity.Enemy;
using Logic.Interfaces.Unity.Player;
using Logic.Interfaces.Unity.Projectiles;
using UnityEngine;
using Zenject;

namespace Features.Combat.Services
{
    /// <summary>Проверяет актуальность участников и синхронно применяет боевые эффекты.</summary>
    public sealed class CombatService : ICombat
    {
        private readonly IHeroHolder _heroes;
        private readonly IEnemyProvider _enemies;
        private readonly IBattleRun _battleRun;
        private readonly IDefendObject _defendObject;
        private readonly ILifetime _sceneLifetime;

        /// <summary>Связывает бой с реестрами участников и временем жизни сцены.</summary>
        public CombatService(IHeroHolder heroes, IEnemyProvider enemies, [InjectOptional] IBattleRun battleRun = null,
            [InjectOptional] IDefendObject defendObject = null, [InjectOptional] ILifetime sceneLifetime = null)
        {
            _heroes = heroes;
            _enemies = enemies;
            _battleRun = battleRun;
            _defendObject = defendObject;
            _sceneLifetime = sceneLifetime;
        }

        /// <inheritdoc/>
        public bool TryHit(IProjectile shot, IEnemy target)
        {
            if (!IsBattleActive || shot == null || shot.IsExpired || _enemies.GetActivation(target) <= 0)
                return false;

            target.TakeDamage(shot.Damage);
            return true;
        }

        /// <inheritdoc/>
        public bool TryApplyDamage(IEnemy source, long sourceActivation, IDamageable target, float damage)
        {
            if (!IsBattleActive || sourceActivation <= 0 || _enemies.GetActivation(source) != sourceActivation)
                return false;

            var hero = _heroes.HeroRx.CurrentValue;
            if (!IsAlive(hero) || !IsAlive(target) ||
                (!ReferenceEquals(target, hero) && !ReferenceEquals(target, _defendObject)))
                return false;

            target.TakeDamage(damage);
            return true;
        }

        /// <inheritdoc/>
        public bool TryHeal(IHero target, float amount)
        {
            if (!IsBattleActive || !ReferenceEquals(target, _heroes.HeroRx.CurrentValue) || !IsAlive(target))
                return false;

            target.Heal(amount);
            return true;
        }

        private bool IsBattleActive => _sceneLifetime?.IsOngoing != false &&
            (_battleRun == null || (_battleRun.Phase == BattlePhase.Active && !_battleRun.IsLeaving));

        private static bool IsAlive(IDamageable target) => target != null &&
            (target is not Object unityObject || unityObject != null) &&
            !target.IsDead && target.Health > 0f;
    }
}
