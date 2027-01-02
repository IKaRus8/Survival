using Assets.Scripts.Logic.Interfaces.Services.DefendLevel;
using Data.Interfaces.Constants;
using Logic.Interfaces.Services.Level.Hero;
using Logic.Interfaces.Unity.Player;
using Logic.Services.Level.Hero;

namespace Logic.Services.Level.Defend
{
    public class DefendLevelHeroHolder : HeroHolder, IDefendHeroesHolder
    {
        protected override string HeroId => Constants.Hero.Id.DefendHero;

        public DefendLevelHeroHolder(IHeroSpawner heroSpawner) : base(heroSpawner)
        {
        }

        void IDefendHeroesHolder.SetHero(IHero hero) => SetHero(hero);
    }
}
