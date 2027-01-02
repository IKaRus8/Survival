using Core.ResourceLoader;
using Data;
using Data.Interfaces;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Services;
using Logic.Services.Level;
using Zenject;

namespace Logic.Installers
{
    public class ProjectContextInstaller : MonoInstaller<ProjectContextInstaller>
    {
        public override void InstallBindings()
        {
            // Services
            ResourceLoaderInstaller.Install(Container);
            Container.Bind<ISceneLoader>().To<SceneLoader>().AsSingle();
            Container.Bind<IGameEntities>().To<GameEntities>().AsSingle();
            Container.Bind<IGameSettings>().To<GameSettings>().AsSingle();
            Container.Bind<ITimerService>().To<TimerService>().AsSingle();
            Container.BindInterfacesTo<LevelLoader>().AsSingle();
        }
    }
}
