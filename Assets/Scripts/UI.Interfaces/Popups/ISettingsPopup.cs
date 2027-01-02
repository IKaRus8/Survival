using System;
using Core.ScreenManager.Interfaces;

namespace UI.Interfaces.Popups
{
    public interface ISettingsPopup : IBaseScreen
    {
        /// <summary>Связывает кнопки окна с явным продолжением боя и выходом в меню.</summary>
        void Bind(Action resume, Action toMenu);
    }
}
