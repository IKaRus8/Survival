using System;
using Features.Battle.Data.Models;

namespace UI.Interfaces.Popups
{
    public interface IGameEndedPopup
    {
        /// <summary>Передаёт окну итог Survival и обработчик выхода. Для Defend итог отсутствует.</summary>
        void Bind(BattleResult result, Action backToMenu);
    }
}
