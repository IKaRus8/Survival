using Cysharp.Threading.Tasks;
using Features.Battle.Data.Models;

namespace Logic.Interfaces.Presenters
{
    public interface ISettingsPopupPresenter
    {
        /// <summary>Открывает одно окно настроек и передаёт ему управление паузой и выходом.</summary>
        UniTask Open(OpenSettings command);

        /// <summary>Отменяет ожидающее окно. При добровольном выходе оставляет открытое окно для повтора перехода.</summary>
        void EndBattle(BattleOutcome outcome);
    }
}
