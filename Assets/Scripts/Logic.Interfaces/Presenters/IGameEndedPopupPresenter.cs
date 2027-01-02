using Cysharp.Threading.Tasks;

namespace Logic.Interfaces.Presenters
{
    public interface IGameEndedPopupPresenter
    {
        /// <summary>Запрашивает показ окна завершения Defend.</summary>
        UniTask ShowPopup();
    }
}
