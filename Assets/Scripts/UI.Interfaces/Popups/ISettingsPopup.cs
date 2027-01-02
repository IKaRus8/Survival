using System;

namespace UI.Interfaces.Popups
{
    public interface ISettingsPopup : IPopupBase
    {
        /// <summary>Связывает действия окна и проверку возможности его закрыть с текущей сценой.</summary>
        void Bind(Action resume, Action toMenu, Func<bool> canClose);
    }
}
