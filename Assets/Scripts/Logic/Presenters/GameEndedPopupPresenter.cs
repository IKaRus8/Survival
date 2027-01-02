using System;
using Core.Events.Interfaces;
using Core.ResourceLoader.Interfaces;
using Core.ScreenManager.Interfaces;
using Cysharp.Threading.Tasks;
using Data.Interfaces.Constants;
using Features.Battle.Data.Models;
using Features.Battle.Interfaces;
using Logic.Interfaces.Presenters;
using Logic.Interfaces.Services.Level;
using Logic.Services.Level;
using UI.Interfaces.Popups;
using UnityEngine;
using Zenject;

namespace Logic.Presenters
{
    public class GameEndedPopupPresenter : IGameEndedPopupPresenter, IInitializable
    {
        private static readonly ScreenDefinition<IGameEndedPopup> Screen = new("GameEndedPopup", ScreenKind.Popup);

        private readonly IScreenManager _screens;
        private readonly IPauseService _pauseService;
        private readonly LevelMenuExit _menuExit;
        private readonly ISettingsPopupPresenter _settings;
        private readonly IEventBus _events;
        private readonly ILifetime _lifetime;
        private readonly IBattleRun _battleRun;
        private bool _showRequested;

        public GameEndedPopupPresenter(
            IScreenManager screens,
            IPauseService pauseService,
            LevelMenuExit menuExit,
            ISettingsPopupPresenter settings,
            IEventBus events,
            ILifetime lifetime,
            [InjectOptional] IBattleRun battleRun)
        {
            _screens = screens;
            _pauseService = pauseService;
            _menuExit = menuExit;
            _settings = settings;
            _events = events;
            _lifetime = lifetime;
            _battleRun = battleRun;
        }

        /// <summary>Подписывает сценический презентер на зафиксированный итог Survival.</summary>
        public void Initialize()
        {
            if (_battleRun != null)
                _events.Subscribe<BattleResult>(OnBattleFinished, _lifetime);
        }

        /// <inheritdoc/>
        public UniTask ShowPopup() => _battleRun == null ? ShowResult(null) : UniTask.CompletedTask;

        private async UniTask ShowResult(BattleResult result)
        {
            if (_showRequested || !CanShow())
                return;

            _showRequested = true;
            _settings.EndBattle(result?.Outcome ?? BattleOutcome.Defeat);
            var token = _lifetime.CancellationToken;
            if (result?.Outcome == BattleOutcome.Defeat &&
                await UniTask.Delay(Constants.Hero.DeathAnimationMilliseconds, cancellationToken: token).SuppressCancellationThrow())
                return;

            if (!CanShow())
                return;

            try
            {
                var popup = await _screens.ShowAsync(Screen, token);
                if (!CanShow())
                {
                    popup?.Close();
                    return;
                }

                popup?.Bind(result, BackToMenu);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                if (!CanShow())
                    return;

                Debug.LogException(exception);
                BackToMenu();
            }
        }

        private void OnBattleFinished(BattleResult result)
        {
            _pauseService.Pause();
            if (result.Outcome == BattleOutcome.Quit)
                _settings.EndBattle(result.Outcome);
            else
                ShowResult(result).Forget();
        }

        private bool CanShow() => _lifetime.IsOngoing && _battleRun?.IsLeaving != true;

        private void BackToMenu()
        {
            _menuExit.LoadMenuAsync().Forget();
        }
    }
}
