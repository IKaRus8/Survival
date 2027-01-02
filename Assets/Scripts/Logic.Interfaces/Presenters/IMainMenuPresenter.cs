using Cysharp.Threading.Tasks;

namespace Logic.Interfaces.Presenters
{
    /// <summary>Принимает команды запуска от кнопок главного меню.</summary>
    public interface IMainMenuPresenter
    {
        /// <summary>Запрашивает новую попытку Survival. Отказ загрузки передаётся вызывающему.</summary>
        UniTask Execute(StartSurvivalCommand command);

        /// <summary>Запрашивает переход к Defend. Отказ загрузки передаётся вызывающему.</summary>
        UniTask Execute(StartDefendCommand command);
    }
}
