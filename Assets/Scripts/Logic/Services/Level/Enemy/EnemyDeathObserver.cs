using System;
using Core.Events.Interfaces;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Providers.Level.Enemies;
using R3;

namespace Logic.Services.Level.Enemy
{
    public class EnemyDeathObserver : IDisposable
    {
        private readonly IEnemyProvider _enemyProvider;
        private readonly IEventBus _events;
        private readonly IDisposable _updateSubscription;

        public EnemyDeathObserver(IEnemyProvider enemyProvider, IEventBus events)
        {
            _enemyProvider = enemyProvider;
            _events = events;
            _updateSubscription = Observable.EveryUpdate().Subscribe(UpdateState);
        }

        private void UpdateState(Unit _)
        {
            foreach (var enemy in _enemyProvider.AliveEnemies)
            {
                if (enemy.IsDead || enemy.Health > 0)
                {
                    continue;
                }

                var position = enemy.Position;
                enemy.Die().Forget();
                if (enemy.IsDead)
                {
                    _events.Publish(new EnemyDied(position));
                }
            }
        }

        public void Dispose()
        {
            _updateSubscription.Dispose();
        }
    }
}
