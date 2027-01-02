namespace UI.Interfaces.View
{
    /// <summary>Отображает оставшееся время попытки в HUD.</summary>
    public interface ILevelTimerView
    {
        /// <summary>Показывает остаток в целых секундах, округлённых вверх.</summary>
        void Show(int secondsRemaining);
    }
}
