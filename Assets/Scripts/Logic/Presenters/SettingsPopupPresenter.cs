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
    public class SettingsPopupPresenter : ISettingsPopupPresenter, IDisposable
    {
        private static readonly ScreenDefinition<ISettingsPopup> Screen = new("SettingsPopup", ScreenKind.Popup);

        private readonly IPauseService _pauseService;
        private readonly IScreenManager _screens;
        private readonly ILifetime _lifetime;
        private readonly LevelMenuExit _menuExit;
        private readonly IBattleRun _battleRun;
        private CancellationTokenSource _opening;
        private ISettingsPopup _popup;
        private IDisposable _commands;
        private IDisposable _closeSubscription;
        private int _bindingId;
        private bool _paused;
        private bool _battleEnded;
        private bool _openingFailed;
        private bool _disposed;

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
        public async UniTask Open(OpenSettings command)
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

                if (CanShow())
                    await LoadPopup(opening.Token);
            }
            finally
            {
                _opening = null;
            }
        }

        private async UniTask LoadPopup(CancellationToken token)
        {
            try
            {
                using var inputBlock = _screens.AcquireInputBlock();
                var popup = await _screens.ShowAsync(Screen, token);
                if (popup == null)
                    return;

                if (token.IsCancellationRequested || !CanShow())
                {
                    popup.Close();
                    return;
                }

                _popup = popup;
                var bindingId = ++_bindingId;
                _closeSubscription = popup.SubscribeClose(() => ReleaseBinding(bindingId));
                _commands = popup.Bind(resume => Handle(resume, bindingId), menu => Handle(menu, bindingId));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                ClosePopup();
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
                ClosePopup();
        }

        /// <summary>Отменяет загрузку и закрывает окно при выгрузке сцены.</summary>
        public void Dispose()
        {
            _disposed = true;
            _opening?.Cancel();
            ClosePopup();
        }

        private bool IsActive => !_disposed && _lifetime.IsOngoing;

        private bool CanShow() => IsActive && !_battleEnded && !_openingFailed &&
            _battleRun?.CanPause != false;

        private void Handle(ResumeBattle command, int bindingId)
        {
            if (!HasBinding(bindingId) || !CanShow())
                return;

            ClosePopup();
            if (!CanShow())
                return;

            _paused = false;
            _pauseService.Resume();
        }

        private void Handle(BackToMenu command, int bindingId)
        {
            if (IsActive && HasBinding(bindingId))
                _menuExit.LoadMenuAsync().Forget();
        }

        private bool HasBinding(int bindingId) => _popup != null && _bindingId == bindingId;

        private void ClosePopup()
        {
            var popup = _popup;
            ReleaseBinding(_bindingId);
            popup?.Close();
        }

        private void ReleaseBinding(int bindingId)
        {
            if (!HasBinding(bindingId))
                return;

            _popup = null;
            _closeSubscription?.Dispose();
            _closeSubscription = null;
            _commands?.Dispose();
            _commands = null;
        }
    }
}
