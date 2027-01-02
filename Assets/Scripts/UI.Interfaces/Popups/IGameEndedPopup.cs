using System;
using Core.ScreenManager.Interfaces;
using Logic.Interfaces.Presenters;

namespace UI.Interfaces.Popups
{
    public interface IGameEndedPopup : IBaseScreen
    {
        /// <summary>Показывает итог и связывает кнопку с командой выхода. Возвращает подписку для снятия привязки.</summary>
        IDisposable Bind(ShowBattleResult command, Action<BackToMenu> backToMenu);
    }
}
