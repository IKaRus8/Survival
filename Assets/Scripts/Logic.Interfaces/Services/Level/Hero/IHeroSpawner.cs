using System.Threading;
using Cysharp.Threading.Tasks;
using Logic.Interfaces.Unity.Player;

namespace Logic.Interfaces.Services.Level.Hero
{
    /// <summary>Создаёт и инициализирует героя в текущей игровой сцене.</summary>
    public interface IHeroSpawner
    {
        /// <summary>Загружает префаб героя по ключу и создаёт его, если запрос ещё актуален.</summary>
        UniTask<IHero> CreateAsync(string heroId, CancellationToken cancellationToken = default);
    }
}
