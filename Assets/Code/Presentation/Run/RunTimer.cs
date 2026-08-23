using System;
using Code.Domain.Events;
using Framework.Domain.Contracts;
using Reflex.Attributes;
using UnityEngine;

namespace Code.Presentation.Run
{
    public sealed class RunTimer : MonoBehaviour
    {
        [Inject] private RunConfig _config = null!;
        [Inject] private IEventBus _eventBus = null!;
        [Inject] private TimerManager _timerManager = null!;

        private IDisposable? _runStartedSubscription;
        private float _remaining;
        private bool _started;
        private bool _finished;

        public event Action? TimeUp;
        public float Remaining => _remaining;

        private void Awake()
        {
            _remaining = _config.TimerSeconds;
        }

        private void OnEnable()
        {
            _runStartedSubscription = _eventBus.Subscribe<RunStarted>(_ =>
            {
                _remaining = _config.TimerSeconds;
                _started = true;
                _finished = false;
            });
        }

        private void OnDisable()
        {
            _runStartedSubscription?.Dispose();
            _runStartedSubscription = null;
        }

        private void Update()
        {
            if (!_started || _finished)
            {
                return;
            }

            _remaining -= _timerManager.DeltaTime;
            if (_remaining > 0f)
            {
                return;
            }

            _remaining = 0f;
            _finished = true;
            TimeUp?.Invoke();
        }
    }
}
