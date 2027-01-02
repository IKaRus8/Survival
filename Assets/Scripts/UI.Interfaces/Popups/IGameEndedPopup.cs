using System;
using Core.ScreenManager.Interfaces;
using Features.Battle.Data.Models;

namespace UI.Interfaces.Popups
{
    public interface IGameEndedPopup : IBaseScreen
    {
        /// <summary>Передаёт окну итог Survival и обработчик выхода. Для Defend итог отсутствует.</summary>
        void Bind(BattleResult result, Action backToMenu);
    }
}
