using System;
using System.Collections.Generic;
using Framework.Domain.Contracts;
using Framework.Domain.Events;
using Loxodon.Framework.ViewModels;

namespace Framework.Presentation.Mvvm
{
    public abstract class GameViewModelBase : ViewModelBase
    {
        private readonly List<IDisposable> _subscriptions = new();
        private bool _subscriptionsDisposed;

        protected IEventBus EventBus { get; }

        protected GameViewModelBase(IEventBus eventBus)
        {
            EventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        }

        protected IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
        {
            var subscription = EventBus.Subscribe(handler);
            if (_subscriptionsDisposed)
            {
                subscription.Dispose();
                return subscription;
            }

            _subscriptions.Add(subscription);
            return subscription;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_subscriptionsDisposed)
            {
                _subscriptionsDisposed = true;
                for (var i = _subscriptions.Count - 1; i >= 0; i--)
                {
                    _subscriptions[i].Dispose();
                }

                _subscriptions.Clear();
            }

            base.Dispose(disposing);
        }
    }
}
