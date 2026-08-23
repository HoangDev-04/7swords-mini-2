using System;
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
            _gameplayMap = _gameplayActions.FindActionMap("Player", throwIfNotFound: false);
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
            if (_runState == RunState.Ended)
            {
                return;
            }

            _isPaused = !_isPaused;
            ApplyPauseSideEffects(_isPaused);
            _eventBus.Publish(new PauseStateChanged(_isPaused));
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
            FindFirstObjectByType<MapBuilder>().Rebuild();
            FindFirstObjectByType<SoldierSpawner>().ResetForReuse();
            FindFirstObjectByType<SoldierSquad>().ResetForReuse();
            _isPaused = false;
            _runState = RunState.Running;
            _timerManager.ResetRun();
            ApplyPauseSideEffects(false);
            _eventBus.Publish(new RunStarted());
        }
    }
}
