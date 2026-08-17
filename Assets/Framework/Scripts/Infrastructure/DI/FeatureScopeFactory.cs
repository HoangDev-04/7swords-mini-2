using System;
using Reflex.Core;

namespace Framework.Infrastructure.DI
{
    public sealed class FeatureScopeFactory
    {
        private readonly Container _parent;

        public FeatureScopeFactory(Container parent)
        {
            _parent = parent ?? throw new ArgumentNullException(nameof(parent));
        }

        public Container Create(string name, Action<ContainerBuilder> install)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Feature scope name is required.", nameof(name));
            }

            return _parent.Scope(builder =>
            {
                builder.SetName(name);
                install?.Invoke(builder);
            });
        }
    }
}
