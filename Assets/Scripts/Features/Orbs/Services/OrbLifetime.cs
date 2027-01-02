using System;
using System.Threading;
using Core.Events.Interfaces;
using Core.ResourceLoader;
using Core.ResourceLoader.Interfaces;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Logic.Interfaces.Providers.Level;

namespace Features.Orbs.Services
{
    /// <summary>Завершает работу сфер при фиксации итога попытки или выгрузке сцены.</summary>
    public sealed class OrbLifetime : IDisposable
    {
        private readonly Lifetime _lifetime = new();
        private readonly IOrbsProvider _orbs;
        private readonly IBattleRun _battleRun;
        private readonly CancellationTokenRegistration _sceneEnd;

        internal ILifetime SubscriptionLifetime => _lifetime;
        internal CancellationToken Token { get; }
        internal bool IsActive =>
            _lifetime.IsOngoing && _battleRun.Phase == BattlePhase.Active && !_battleRun.IsLeaving;

        /// <summary>Связывает срок сфер с текущей попыткой и сроком её сцены.</summary>
        public OrbLifetime(ILifetime sceneLifetime, IBattleRun battleRun, IEventBus events, IOrbsProvider orbs)
        {
            _orbs = orbs;
            _battleRun = battleRun;
            Token = _lifetime.CancellationToken;
            _sceneEnd = sceneLifetime.CancellationToken.Register(Dispose);

            if (IsActive)
                events.Subscribe<BattleResult>(OnBattleFinished, _lifetime);
            else
                Dispose();
        }

        private void OnBattleFinished(BattleResult result)
        {
            if (result.RunId == _battleRun.Spec.RunId)
                Dispose();
        }

        /// <summary>Прерывает ожидающие операции и уничтожает оставшиеся сферы вместе с их полётом.</summary>
        public void Dispose()
        {
            if (!_lifetime.IsOngoing)
                return;

            _sceneEnd.Dispose();
            var instances = _orbs.Orbs.ToArray();
            _orbs.Orbs.Clear();
            _lifetime.Dispose();

            foreach (var orb in instances)
            {
                if (orb != null && (orb is not UnityEngine.Object orbObject || orbObject != null))
                    orb.DestroyOrb();
            }
        }
    }
}
