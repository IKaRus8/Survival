using Cysharp.Threading.Tasks;
using Logic.Interfaces.Presenters;

namespace UI.Buttons
{
    public class PlayButton : MenuPlayButton
    {
        /// <inheritdoc/>
        protected override UniTask Execute(IMainMenuPresenter presenter) => presenter.Execute(new StartSurvivalCommand());
    }
}
