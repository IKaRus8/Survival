using System;
using System.Threading;
using Core.ResourceLoader.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Enums;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Features.Combat.Interfaces;
using Logic.Interfaces.Providers.Level;
using Logic.Interfaces.Services.Level;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity;
using Logic.Interfaces.Unity.Player;
using Logic.RuntimeData.Rectangles;
using R3;
using Utilities.Extensions;
using Zenject;

namespace Logic.Services.Level
{
    public class OrbTaker : IPauseHandler, IDisposable
    {
        private readonly IOrbsProvider _orbsProvider;
        private readonly ICombat _combat;
        private readonly IDisposable _heroSubscription;
        private readonly CancellationTokenSource _lifetime;
        private readonly CancellationToken _lifetimeToken;
        private readonly IBattleRun _battleRun;

        private IDisposable _tickSubscription;
        private IHero _hero;
        private int _heroVersion;
        private bool _paused;
        private bool _disposed;

        /// <summary>Связывает подбор сфер с героем, сценой и текущей попыткой.</summary>
        public OrbTaker(IOrbsProvider orbsProvider, IHeroHolder heroHolder, ICombat combat, ILifetime sceneLifetime,
            [InjectOptional] IBattleRun battleRun)
        {
            _orbsProvider = orbsProvider;
            _combat = combat;
            _lifetime = CancellationTokenSource.CreateLinkedTokenSource(sceneLifetime.CancellationToken);
            _lifetimeToken = _lifetime.Token;
            _battleRun = battleRun;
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
            _heroVersion++;
            _hero = hero;
            StopTicks();
            UpdateSubscription();
        }

        private void UpdateSubscription()
        {
            if (!_paused && IsAvailable(_hero))
            {
                _tickSubscription ??= Observable.Interval(TimeSpan.FromSeconds(1)).Subscribe(Tick);
            }
            else
            {
                StopTicks();
            }
        }

        private void StopTicks()
        {
            _tickSubscription?.Dispose();
            _tickSubscription = null;
        }

        private bool IsSceneActive => !_disposed && !_lifetimeToken.IsCancellationRequested;

        private bool IsAvailable(IHero hero) =>
            IsSceneActive &&
            (_battleRun == null || (_battleRun.Phase == BattlePhase.Active && !_battleRun.IsLeaving)) &&
            hero != null && (hero is not UnityEngine.Object heroObject || heroObject != null) &&
            !hero.IsDead && hero.Transform != null;

        private void Tick(Unit _)
        {
            var hero = _hero;
            if (_paused || !IsAvailable(hero))
            {
                StopTicks();
                return;
            }

            var heroRectangle = new Rectangle(hero.Position, 4f);
            foreach (var orb in _orbsProvider.Orbs.ToArray())
            {
                if (orb == null || (orb is UnityEngine.Object orbObject && orbObject == null))
                {
                    _orbsProvider.RemoveOrb(orb);
                    continue;
                }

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
            var heroVersion = _heroVersion;
            try
            {
                await orb.FlyTo(hero.Position).AttachExternalCancellation(_lifetimeToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                if (IsSceneActive)
                    _orbsProvider.RemoveOrb(orb);
            }

            if (_paused && CanApply())
                await UniTask.WaitWhile(() => _paused && CanApply(), cancellationToken: _lifetimeToken)
                    .SuppressCancellationThrow();

            if (!_paused && CanApply())
                ApplyOrbEffect(orbType, hero);

            bool CanApply() => heroVersion == _heroVersion && IsAvailable(hero);
        }

        private void ApplyOrbEffect(OrbTypes orbType, IHero hero)
        {
            switch (orbType)
            {
                case OrbTypes.Heal:
                    _combat.TryHeal(hero, hero.Model.Health * 0.1f);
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
            if (_disposed)
                return;

            _disposed = true;
            _heroSubscription.Dispose();
            StopTicks();
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
    }
}
