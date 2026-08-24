using System;
using Code.Application;
using Code.Domain.Events;
using Code.Presentation.Map;
using Code.Presentation.Soldier;
using Framework.Domain.Contracts;
using Framework.Infrastructure.Input;
using Reflex.Attributes;
using UnityEngine;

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
        [Inject] private InputManager _input = null!;

        private IDisposable? _pauseToggleSubscription;
        private RunTimer _runTimer = null!;
        private bool _isPaused;
        private RunState _runState = RunState.Running;

        public bool IsPaused => _isPaused;
        public RunState RunState => _runState;

        private void OnEnable()
        {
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
            if (locked)
            {
                _input.DisableMap(Constants.INPUT_MAP_PLAYER);
            }
            else if (!_isPaused)
            {
                _input.EnableMap(Constants.INPUT_MAP_PLAYER);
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

            if (paused)
            {
                _input.DisableMap(Constants.INPUT_MAP_PLAYER);
            }
            else
            {
                _input.EnableMap(Constants.INPUT_MAP_PLAYER);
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

