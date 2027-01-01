using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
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
    public class GameEndedPopupPresenter : IGameEndedPopupPresenter, IInitializable, IDisposable
    {
        private const string GameEndedPopupKey = "GameEndedPopup";

        private readonly IPopupSystem _popupSystem;
        private readonly IPauseService _pauseService;
        private readonly LevelMenuExit _menuExit;
        private readonly IBattleRun _battleRun;
        private readonly CancellationTokenSource _lifetime = new();

        public GameEndedPopupPresenter(
            IPopupSystem popupSystem,
            IPauseService pauseService,
            LevelMenuExit menuExit,
            [InjectOptional] IBattleRun battleRun)
        {
            _popupSystem = popupSystem;
            _pauseService = pauseService;
            _menuExit = menuExit;
            _battleRun = battleRun;
        }

        /// <summary>Подписывает окно результата на завершение сценической попытки Survival.</summary>
        public void Initialize()
        {
            if (_battleRun != null)
            {
                _battleRun.BattleFinished += OnBattleFinished;
            }
        }

        public UniTask ShowPopup()
        {
            return ShowResult(null);
        }

        /// <summary>Отписывает презентер и отменяет ожидание показа после смерти.</summary>
        public void Dispose()
        {
            if (_battleRun != null)
            {
                _battleRun.BattleFinished -= OnBattleFinished;
            }

            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private void OnBattleFinished(BattleResult result)
        {
            _pauseService.Pause();
            if (result.Outcome != BattleOutcome.Quit)
            {
                ShowResult(result).Forget();
            }
        }

        private async UniTask ShowResult(BattleResult result)
        {
            if (result?.Outcome == BattleOutcome.Defeat)
            {
                await UniTask.Delay(Constants.Hero.DeathAnimationMilliseconds, cancellationToken: _lifetime.Token);
            }

            var popup = await _popupSystem.ShowPopup<IGameEndedPopup>(GameEndedPopupKey, CanShow);
            popup?.Bind(result, BackToMenu);
        }

        private bool CanShow()
        {
            return !_lifetime.IsCancellationRequested && _battleRun?.IsLeaving != true;
        }

        private void BackToMenu()
        {
            _menuExit.LoadMenuAsync().Forget();
        }
    }
}
