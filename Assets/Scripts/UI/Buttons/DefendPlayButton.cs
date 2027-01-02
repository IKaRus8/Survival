using Cysharp.Threading.Tasks;
using Logic.Interfaces.Presenters;

namespace UI.Buttons
{
    public class DefendPlayButton : MenuPlayButton
    {
        /// <inheritdoc/>
        protected override UniTask Execute(IMainMenuPresenter presenter) => presenter.Execute(new StartDefendCommand());
    }
}
