using Logic.Interfaces.Presenters;

namespace UI.Interfaces.View
{
    /// <summary>Отображает оставшееся время попытки в HUD.</summary>
    public interface ILevelTimerView
    {
        /// <summary>Показывает остаток времени из снимка HUD текущей попытки.</summary>
        void Show(BattleHudSnapshot snapshot);
    }
}
