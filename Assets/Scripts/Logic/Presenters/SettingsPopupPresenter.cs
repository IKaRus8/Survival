using System;
using Cysharp.Threading.Tasks;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Logic.Interfaces.Presenters;
using Logic.Interfaces.Services;
using Logic.Interfaces.Services.Level;
using Logic.Services.Level;
using UI.Interfaces.Popups;
using Zenject;

namespace Logic.Presenters
{
    public class SettingsPopupPresenter : ISettingsPopupPresenter, IDisposable
    {
        private const string SettingsPopupKey = "SettingsPopup";

        private readonly IPauseService _pauseService;
        private readonly IPopupSystem _popupSystem;
        private readonly LevelMenuExit _menuExit;
        private readonly IBattleRun _battleRun;
        private bool _disposed;

        public SettingsPopupPresenter(
            IPauseService pauseService,
            IPopupSystem popupSystem,
            LevelMenuExit menuExit,
            [InjectOptional] IBattleRun battleRun)
        {
            _pauseService = pauseService;
            _popupSystem = popupSystem;
            _menuExit = menuExit;
            _battleRun = battleRun;
        }

        public async UniTask Show()
        {
            if (!CanShow())
            {
                return;
            }

            _pauseService.Pause();
            var popup = await _popupSystem.ShowPopup<ISettingsPopup>(SettingsPopupKey, CanShow);
            popup?.Bind(Resume, ToMenu, () => _battleRun?.IsLeaving != true);
        }

        /// <summary>Запрещает показ ожидающих экземпляров из выгружаемой сцены.</summary>
        public void Dispose()
        {
            _disposed = true;
        }

        private bool CanShow()
        {
            return !_disposed && (_battleRun == null || _battleRun.Phase == BattlePhase.Active);
        }

        private void Resume()
        {
            if (CanShow())
            {
                _pauseService.Resume();
            }
        }

        private void ToMenu()
        {
            _menuExit.LoadMenuAsync().Forget();
        }
    }
}
