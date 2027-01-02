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
    public class GameEndedPopupPresenter : IGameEndedPopupPresenter, IInitializable, IDisposable
    {
        private static readonly ScreenDefinition<IGameEndedPopup> Screen = new("GameEndedPopup", ScreenKind.Popup);

        private readonly IScreenManager _screens;
        private readonly IPauseService _pauseService;
        private readonly LevelMenuExit _menuExit;
        private readonly ISettingsPopupPresenter _settings;
        private readonly IEventBus _events;
        private readonly ILifetime _lifetime;
        private readonly IBattleRun _battleRun;
        private IDisposable _battleSubscription;
        private IGameEndedPopup _popup;
        private IDisposable _commands;
        private IDisposable _closeSubscription;
        private int _bindingId;
        private bool _showRequested;
        private bool _disposed;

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
                _battleSubscription = _events.Subscribe<BattleResult>(OnBattleFinished, _lifetime);
        }

        /// <inheritdoc/>
        public UniTask ShowPopup() => _battleRun == null ? ShowResult(new ShowBattleResult(null)) : UniTask.CompletedTask;

        private async UniTask ShowResult(ShowBattleResult command)
        {
            if (_showRequested || !CanShow())
                return;

            _showRequested = true;
            var result = command.Result;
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
                if (popup == null)
                    return;

                if (!CanShow())
                {
                    popup.Close();
                    return;
                }

                _popup = popup;
                var bindingId = ++_bindingId;
                _closeSubscription = popup.SubscribeClose(() => ReleaseBinding(bindingId));
                _commands = popup.Bind(command, menu => Handle(menu, bindingId));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                ClosePopup();
                if (!CanShow())
                    return;

                Debug.LogException(exception);
                _menuExit.LoadMenuAsync().Forget();
            }
        }

        private void OnBattleFinished(BattleResult result)
        {
            if (!IsActive || !ReferenceEquals(_battleRun.Result, result))
                return;

            _pauseService.Pause();
            if (result.Outcome == BattleOutcome.Quit)
                _settings.EndBattle(result.Outcome);
            else
                ShowResult(new ShowBattleResult(result)).Forget();
        }

        /// <summary>Завершает подписки и закрывает окно при выгрузке сцены.</summary>
        public void Dispose()
        {
            _disposed = true;
            _battleSubscription?.Dispose();
            _battleSubscription = null;
            ClosePopup();
        }

        private bool IsActive => !_disposed && _lifetime.IsOngoing;

        private bool CanShow() => IsActive && _battleRun?.IsLeaving != true;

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
