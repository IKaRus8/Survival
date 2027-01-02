using Logic.Interfaces.Presenters;
using Logic.Presenters;
using Zenject;

namespace Logic.Installers
{
    public class MainMenuSceneInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.Bind<IMainMenuPresenter>().To<MainMenuPresenter>().AsSingle();
        }
    }
}
