using Logic.Interfaces.Unity.Enemy;
using R3;

namespace Logic.Interfaces.Services.Player
{
    /// <summary>Публикует выбранную боем цель текущего героя.</summary>
    public interface IPlayerTargetObserver
    {
        /// <summary>Текущая цель или null, когда подходящего врага нет.</summary>
        ReadOnlyReactiveProperty<IEnemy> TargetRx { get; }
    }
}
