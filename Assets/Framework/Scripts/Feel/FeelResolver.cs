using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Framework.Domain.Contracts;
using Framework.Domain.Events;
using UnityEngine;

namespace Framework.Feel
{
    public sealed class FeelResolver : IDisposable
    {
        private readonly IEventBus _eventBus;
        private readonly FeelMap _feelMap;
        private readonly IFeelPlayer _player;
        private readonly List<IDisposable> _subscriptions = new();
        private readonly CancellationTokenSource _cts = new();

        public FeelResolver(IEventBus eventBus, FeelMap feelMap, IFeelPlayer player)
        {
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _feelMap = feelMap ?? throw new ArgumentNullException(nameof(feelMap));
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }


        public void Subscribe<TEvent>(Func<TEvent, FeelContext> toContext) where TEvent : struct, IGameEvent
        {
            if (toContext == null)
            {
                throw new ArgumentNullException(nameof(toContext));
            }

            _subscriptions.Add(_eventBus.Subscribe<TEvent>(e => Play<TEvent>(toContext(e))));
        }

        public void Play<TEvent>(FeelContext context) where TEvent : struct
        {
            if (!_feelMap.TryResolve<TEvent>(out var feedback))
            {
                return;
            }

            RunSteps(feedback, context, _cts.Token).Forget();
        }

        internal async UniTaskVoid RunSteps(Feedback feedback, FeelContext context, CancellationToken cancellationToken)
        {
            var steps = feedback.Steps;
            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                if (step == null)
                {
                    continue;
                }

                if (step.Delay > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(step.Delay), DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, cancellationToken);
                }

                cancellationToken.ThrowIfCancellationRequested();
                _player.PlayStep(step, context);
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            _cts.Dispose();
            for (var i = _subscriptions.Count - 1; i >= 0; i--)
            {
                _subscriptions[i].Dispose();
            }

            _subscriptions.Clear();
        }
    }
}
