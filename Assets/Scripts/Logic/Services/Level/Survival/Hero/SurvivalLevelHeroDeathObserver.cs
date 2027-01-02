using System;
using Cysharp.Threading.Tasks;
using Features.Battle.Interfaces;
using Logic.Interfaces.Services.Level.Hero;
using Logic.Interfaces.Services.Player;
using Logic.Interfaces.Unity.Player;
using R3;
using UnityEngine;

namespace Logic.Services.Level.Survival.Hero
{
    public class SurvivalLevelHeroDeathObserver : IHeroDeathObserver, IDisposable
    {
        private readonly IHeroHolder _heroHolder;
        private readonly IBattleRun _battleRun;
        private readonly IDisposable _heroSubscription;
        private IHero _hero;

        public event Action HeroDie;

        public SurvivalLevelHeroDeathObserver(IHeroHolder heroHolder, IBattleRun battleRun)
        {
            _heroHolder = heroHolder;
            _battleRun = battleRun;
            _heroSubscription = _heroHolder.HeroRx.Subscribe(ObserveHero);
        }

        private void ObserveHero(IHero hero)
        {
            if (_hero != null)
            {
                _hero.LethalDamageTaken -= OnLethalDamage;
            }

            _hero = hero;
            if (_hero != null)
            {
                _hero.LethalDamageTaken += OnLethalDamage;
            }
        }

        private void OnLethalDamage()
        {
            var hero = _hero;
            _battleRun.ReportHeroDeath(Time.frameCount);

            _heroHolder.HeroDie();
            HeroDie?.Invoke();
            hero.Die().Forget();
        }

        public void Dispose()
        {
            _heroSubscription.Dispose();
            ObserveHero(null);
        }
    }
}
