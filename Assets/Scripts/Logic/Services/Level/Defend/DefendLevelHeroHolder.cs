using System;
using Assets.Scripts.Logic.Interfaces.Services.DefendLevel;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Logic.Interfaces.Services.Level.Hero;
using Logic.Interfaces.Unity.Player;
using R3;
using UnityEngine;
using Zenject;

namespace Logic.Services.Level.Defend
{
    public class DefendLevelHeroHolder : IDefendHeroesHolder, IInitializable, IDisposable
    {
        private readonly IHeroSpawner _heroSpawner;
        private bool _started;
        private bool _disposed;

        public ReactiveProperty<IHero> HeroRx { get; } = new ReactiveProperty<IHero>();

        public DefendLevelHeroHolder(IHeroSpawner heroSpawner)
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
            CreateHeroAsync().Forget();
        }

        public void HeroDie()
        {
            GameObject.Destroy(HeroRx.Value.Transform.gameObject, 2f);

            SetHero(null);
        }

        public void SetHero(IHero hero)
        {
            if (!_disposed)
            {
                HeroRx.Value = hero;
            }
        }

        void IDisposable.Dispose()
        {
            _disposed = true;
            HeroRx.Dispose();
        }

        private async UniTask CreateHeroAsync()
        {
            var hero = await _heroSpawner.CreateAsync(Constants.Hero.Id.DefendHero);
            if (_disposed)
            {
                if (hero.Transform != null)
                {
                    GameObject.Destroy(hero.Transform.gameObject);
                }

                return;
            }

            SetHero(hero);
        }
    }
}
