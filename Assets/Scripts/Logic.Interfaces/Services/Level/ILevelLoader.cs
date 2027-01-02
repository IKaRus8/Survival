using Cysharp.Threading.Tasks;

namespace Logic.Interfaces.Services.Level
{
    public interface ILevelLoader
    {
        /// <summary>Загружает Survival с новой спецификацией. Повтор во время загрузки пропускается.</summary>
        UniTask LoadLevel();
    }
}
