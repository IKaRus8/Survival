using System;
using System.Threading;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Enums;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity;
using Logic.Interfaces.Unity.Player;
using Logic.RuntimeData.Rectangles;
using R3;
using Utilities.Extensions;

namespace Logic.Services.Level
{
    public class OrbTaker : IPauseHandler, IDisposable
    {
        private readonly IOrbsProvider _orbsProvider;
        private readonly IDisposable _heroSubscription;
        private readonly CancellationToken _sceneCancellation;

        private IDisposable _tickSubscription;
        private IHero _hero;
        private bool _paused;
        private bool _disposed;

        public OrbTaker(IOrbsProvider orbsProvider, IHeroHolder heroHolder, ILifetime sceneLifetime)
        {
            _orbsProvider = orbsProvider;
            _sceneCancellation = sceneLifetime.CancellationToken;
            _heroSubscription = heroHolder.HeroRx.Subscribe(OnHeroChanged);
        }

        public void Pause()
        {
            _paused = true;
            UpdateSubscription();
        }

        public void Resume()
        {
            _paused = false;
            UpdateSubscription();
        }

        private void OnHeroChanged(IHero hero)
        {
            _hero = hero;
            UpdateSubscription();
        }

        private void UpdateSubscription()
        {
            _tickSubscription?.Dispose();
            _tickSubscription = null;
            if (!_disposed && !_paused && IsAvailable(_hero))
            {
                _tickSubscription = Observable.Interval(TimeSpan.FromSeconds(1)).Subscribe(Tick);
            }
        }

        private bool IsAvailable(IHero hero) =>
            !_disposed && !_sceneCancellation.IsCancellationRequested &&
            hero != null && !hero.IsDead && hero.Transform != null;

        private void Tick(Unit _)
        {
            var hero = _hero;
            if (!IsAvailable(hero))
            {
                return;
            }

            var heroRectangle = new Rectangle(hero.Position, 4f);
            foreach (var orb in _orbsProvider.Orbs.ToArray())
            {
                if (orb.IsTaken)
                {
                    continue;
                }

                var orbRectangle = new Rectangle(orb.Position, 1f);
                if (heroRectangle.IsIntersection(orbRectangle))
                {
                    TakeOrb(orb, hero).Forget();
                }
            }
        }

        private async UniTask TakeOrb(IOrb orb, IHero hero)
        {
            var orbType = orb.OrbType;
            try
            {
                await orb.FlyTo(hero.Position).AttachExternalCancellation(_sceneCancellation);
                if (ReferenceEquals(hero, _hero) && IsAvailable(hero))
                {
                    ApplyOrbEffect(orbType, hero);
                }
            }
            finally
            {
                _orbsProvider.RemoveOrb(orb);
            }
        }

        private static void ApplyOrbEffect(OrbTypes orbType, IHero hero)
        {
            switch (orbType)
            {
                case OrbTypes.Heal:
                    hero.Heal(hero.Model.Health * 0.1f);
                    break;
                case OrbTypes.None:
                case OrbTypes.Experience:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(orbType), orbType, null);
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _heroSubscription.Dispose();
            _tickSubscription?.Dispose();
        }
    }
}
