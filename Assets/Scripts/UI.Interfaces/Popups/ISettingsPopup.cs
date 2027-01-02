using System;
using Core.ScreenManager.Interfaces;
using Logic.Interfaces.Presenters;

namespace UI.Interfaces.Popups
{
    public interface ISettingsPopup : IBaseScreen
    {
        /// <summary>Связывает кнопки с командами. Возвращает подписку для снятия привязки.</summary>
        IDisposable Bind(Action<ResumeBattle> resume, Action<BackToMenu> toMenu);
    }
}
