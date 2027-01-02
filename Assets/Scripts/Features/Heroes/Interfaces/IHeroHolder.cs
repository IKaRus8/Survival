using Logic.Interfaces.Unity.Player;
using R3;

namespace Logic.Interfaces.Services.Player
{
    /// <summary>Хранит текущего героя игровой сцены.</summary>
    public interface IHeroHolder
    {
        /// <summary>Сообщает о текущем герое и отдаёт null после его удаления.</summary>
        ReadOnlyReactiveProperty<IHero> HeroRx { get; }

        /// <summary>Убирает текущего героя из состава участников после смерти.</summary>
        void HeroDie();
    }
}
