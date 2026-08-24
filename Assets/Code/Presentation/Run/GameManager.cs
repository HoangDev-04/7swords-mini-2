using System;
using Code.Application;
using Code.Domain.Events;
using Code.Presentation.Map;
using Code.Presentation.Soldier;
using Framework.Domain.Contracts;
using Reflex.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Code.Presentation.Run
{
    public enum RunState
    {
        Running,
        Ended
    }

    public sealed class GameManager : MonoBehaviour
    {
        [Inject] private IEventBus _eventBus = null!;
        [Inject] private TimerManager _timerManager = null!;

        [SerializeField] private InputActionAsset _gameplayActions = null!;

        private InputActionMap _gameplayMap = null!;
        private IDisposable? _pauseToggleSubscription;
        private RunTimer _runTimer = null!;
        private bool _isPaused;
        private RunState _runState = RunState.Running;

        public bool IsPaused => _isPaused;
        public RunState RunState => _runState;

        private void OnEnable()
        {
            _gameplayMap = _gameplayActions.FindActionMap(Constants.INPUT_MAP_PLAYER, throwIfNotFound: false);
            _runTimer = FindFirstObjectByType<RunTimer>();
            _runTimer.TimeUp += EndRun;
            SoldierSquad.SquadWiped += EndRun;
            _pauseToggleSubscription = _eventBus.Subscribe<PauseToggledRequested>(_ => OnPauseToggleRequested());
        }

        private void OnDisable()
        {
            _runTimer.TimeUp -= EndRun;
            SoldierSquad.SquadWiped -= EndRun;
            _pauseToggleSubscription?.Dispose();
            _pauseToggleSubscription = null;
        }

        private void EndRun()
        {
            if (_runState == RunState.Ended)
            {
                return;
            }

            _runState = RunState.Ended;
            _timerManager.EndRun();
            if (_isPaused)
            {
                _isPaused = false;
                ApplyPauseSideEffects(false);
                _eventBus.Publish(new PauseStateChanged(false));
            }
        }

        private void OnPauseToggleRequested()
        {
            if (_runState == RunState.Ended || _timerManager.IsCountingDown)
            {
                return;
            }

            _isPaused = !_isPaused;
            ApplyPauseSideEffects(_isPaused);
            _eventBus.Publish(new PauseStateChanged(_isPaused));
        }

        public void SetCountdownLock(bool locked)
        {
            if (_gameplayMap == null)
            {
                _gameplayMap = _gameplayActions.FindActionMap(Constants.INPUT_MAP_PLAYER, throwIfNotFound: false);
            }

            if (_gameplayMap == null)
            {
                return;
            }

            if (locked)
            {
                _gameplayMap.Disable();
            }
            else if (!_isPaused)
            {
                _gameplayMap.Enable();
            }
        }

        private void ApplyPauseSideEffects(bool paused)
        {
            if (paused)
            {
                _timerManager.Pause();
                Time.timeScale = 0f;
            }
            else
            {
                _timerManager.Resume();
                Time.timeScale = 1f;
            }

            AudioListener.pause = paused;

            if (_gameplayMap != null)
            {
                if (paused)
                {
                    _gameplayMap.Disable();
                }
                else
                {
                    _gameplayMap.Enable();
                }
            }
        }

        public void Restart()
        {
            foreach (var builder in FindObjectsByType<MapBuilder>(FindObjectsSortMode.None)) builder.Rebuild();
            foreach (var spawner in FindObjectsByType<SoldierSpawner>(FindObjectsSortMode.None)) spawner.ResetForReuse();
            foreach (var squad in FindObjectsByType<SoldierSquad>(FindObjectsSortMode.None)) squad.ResetForReuse();
            _isPaused = false;
            _runState = RunState.Running;
            _timerManager.ResetRun();
            ApplyPauseSideEffects(false);
            var session = FindFirstObjectByType<RunSession>();
            if (session != null)
            {
                session.StartRun();
            }
            else
            {
                _eventBus.Publish(new RunStarted());
            }
        }
    }
}

