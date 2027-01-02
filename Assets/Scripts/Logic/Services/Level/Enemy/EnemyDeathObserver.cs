using System;
using Core.Events.Interfaces;
using Features.Enemies.Interfaces;
using R3;

namespace Logic.Services.Level.Enemy
{
    public class EnemyDeathObserver : IDisposable
    {
        private readonly IEnemyRegistry _enemies;
        private readonly IEventBus _events;
        private readonly IDisposable _updateSubscription;

        public EnemyDeathObserver(IEnemyRegistry enemies, IEventBus events)
        {
            _enemies = enemies;
            _events = events;
            _updateSubscription = Observable.EveryUpdate().Subscribe(UpdateState);
        }

        private void UpdateState(Unit _)
        {
            foreach (var enemy in _enemies.GetPendingDeaths())
            {
                if (_enemies.TryConfirmDeath(enemy, out var position))
                    _events.Publish(new EnemyDied(position));
            }
        }

        public void Dispose()
        {
            _updateSubscription.Dispose();
        }
    }
}
