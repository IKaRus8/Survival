using Data.Interfaces.Constants;
using Features.Enemies.Interfaces;
using Logic.Interfaces.Providers.Level.Enemies;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Level.Enemy;
using UnityEngine;

namespace Logic.Services.Level.Survival.Enemy
{
    public class SurvivalLevelEnemySpawner : EnemySpawnerBase
    {
        private readonly IGridSystem _gridSystem;

        protected override string EnemyId => Constants.Enemy.Id.SimpleEnemy;

        public SurvivalLevelEnemySpawner(
            IGridSystem gridSystem,
            IEnemySpawnSettingsProvider enemySpawnSettingsProvider,
            IEnemyFactory factory,
            IEnemyRegistry enemies)
            : base(enemySpawnSettingsProvider, factory, enemies)
        {
            _gridSystem = gridSystem;
        }

        protected override Vector3? GetSpawnPosition()
        {
            return _gridSystem.GetRandomGridPlaneWithOutHero()?.ElementRectangle.RandomPosition;
        }
    }
}
