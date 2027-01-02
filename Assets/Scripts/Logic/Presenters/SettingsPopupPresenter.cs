using System;
using System.Threading;
using Core.ResourceLoader.Interfaces;
using Core.ScreenManager.Interfaces;
using Cysharp.Threading.Tasks;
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
    public class SettingsPopupPresenter : ISettingsPopupPresenter
    {
        private static readonly ScreenDefinition<ISettingsPopup> Screen = new("SettingsPopup", ScreenKind.Popup);

        private readonly IPauseService _pauseService;
        private readonly IScreenManager _screens;
        private readonly ILifetime _lifetime;
        private readonly LevelMenuExit _menuExit;
        private readonly IBattleRun _battleRun;
        private CancellationTokenSource _opening;
        private ISettingsPopup _popup;
        private bool _paused;
        private bool _battleEnded;
        private bool _openingFailed;

        public SettingsPopupPresenter(
            IPauseService pauseService,
            IScreenManager screens,
            ILifetime lifetime,
            LevelMenuExit menuExit,
            [InjectOptional] IBattleRun battleRun)
        {
            _pauseService = pauseService;
            _screens = screens;
            _lifetime = lifetime;
            _menuExit = menuExit;
            _battleRun = battleRun;
        }

        /// <inheritdoc/>
        public async UniTask Show()
        {
            if (_opening != null || _popup != null || !CanShow())
                return;

            using var opening = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.CancellationToken);
            _opening = opening;
            try
            {
                if (!_paused)
                {
                    _pauseService.Pause();
                    _paused = true;
                }

                await Open(opening.Token);
            }
            finally
            {
                _opening = null;
            }
        }

        private async UniTask Open(CancellationToken token)
        {
            try
            {
                using var inputBlock = _screens.AcquireInputBlock();
                var popup = await _screens.ShowAsync(Screen, token);
                if (popup == null)
                    return;

                if (!CanShow())
                {
                    popup.Close();
                    return;
                }

                _popup = popup;
                popup.Bind(() => Resume(popup), () => ToMenu(popup));
                popup.SubscribeClose(() => _popup = null);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                if (token.IsCancellationRequested || !CanShow())
                    return;

                _openingFailed = true;
                Debug.LogException(exception);
                _menuExit.LoadMenuAsync().Forget();
            }
        }

        /// <inheritdoc/>
        public void EndBattle(BattleOutcome outcome)
        {
            _battleEnded = true;
            _opening?.Cancel();
            if (outcome != BattleOutcome.Quit)
                _popup?.Close();
        }

        private bool CanShow() => _lifetime.IsOngoing && !_battleEnded && !_openingFailed &&
            (_battleRun == null || _battleRun.Phase == BattlePhase.Active && !_battleRun.IsLeaving);

        private void Resume(ISettingsPopup popup)
        {
            if (_popup != popup || !CanShow())
                return;

            popup.Close();
            _paused = false;
            _pauseService.Resume();
        }

        private void ToMenu(ISettingsPopup popup)
        {
            if (_popup == popup)
                _menuExit.LoadMenuAsync().Forget();
        }
    }
}
