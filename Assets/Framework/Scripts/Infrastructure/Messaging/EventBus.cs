using System;
using Framework.Domain.Contracts;
using Framework.Domain.Events;
using Loxodon.Framework.Messaging;

namespace Framework.Infrastructure.Messaging
{
    public sealed class EventBus : IEventBus
    {
        private readonly IMessenger _messenger;

        public EventBus(IMessenger messenger)
        {
            _messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
        }

        public void Publish<TEvent>(TEvent gameEvent) where TEvent : struct, IGameEvent
        {
            _messenger.Publish(gameEvent);
        }

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            return _messenger.Subscribe(handler);
        }
    }
}