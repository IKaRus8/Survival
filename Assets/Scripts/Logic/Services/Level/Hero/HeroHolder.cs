using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Services.Level.Hero;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity.Player;
using R3;
using Zenject;

namespace Logic.Services.Level.Hero
{
    public abstract class HeroHolder : IHeroHolder, IInitializable, IDisposable
    {
        private readonly IHeroSpawner _heroSpawner;
        private readonly CancellationTokenSource _lifetime = new();
        private bool _started;
        private bool _disposed;

        protected abstract string HeroId { get; }

        public ReactiveProperty<IHero> HeroRx { get; } = new();

        protected HeroHolder(IHeroSpawner heroSpawner)
        {
            _heroSpawner = heroSpawner;
        }

        void IInitializable.Initialize()
        {
            if (_started || _disposed)
            {
                return;
            }

            _started = true;
            CreateHeroAsync(_lifetime.Token).Forget();
        }

        public void HeroDie()
        {
            var hero = HeroRx.Value;
            if (hero?.Transform != null)
            {
                UnityEngine.Object.Destroy(hero.Transform.gameObject, 2f);
            }

            SetHero(null);
        }

        /// <summary>Публикует нового героя, пока держатель активен.</summary>
        protected void SetHero(IHero hero)
        {
            if (!_disposed)
            {
                HeroRx.Value = hero;
            }
        }

        void IDisposable.Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _lifetime.Cancel();
            _lifetime.Dispose();
            HeroRx.Dispose();
        }

        private async UniTask CreateHeroAsync(CancellationToken cancellationToken)
        {
            var hero = await _heroSpawner.CreateAsync(HeroId, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                if (hero?.Transform != null)
                {
                    UnityEngine.Object.Destroy(hero.Transform.gameObject);
                }

                return;
            }

            SetHero(hero);
        }
    }
}
