using Framework.Domain.Contracts;
using Framework.Infrastructure.DI;
using Framework.Infrastructure.Messaging;
using Framework.Infrastructure.Persistence;
using Loxodon.Framework.Binding;
using Loxodon.Framework.Contexts;
using Loxodon.Framework.Messaging;
using Reflex.Core;
using UnityEngine;
using Lifetime = Reflex.Enums.Lifetime;
using Resolution = Reflex.Enums.Resolution;

namespace Framework.Installers
{
    public sealed class FrameworkInstaller : MonoBehaviour, IInstaller
    {
        private static bool _bindingServiceStarted;

        private void Awake()
        {
            if (_bindingServiceStarted)
            {
                return;
            }

            _bindingServiceStarted = true;
            new BindingServiceBundle(Context.GetApplicationContext().GetContainer()).Start();
        }

        public void InstallBindings(ContainerBuilder containerBuilder)
        {
            containerBuilder.RegisterFactory<IMessenger>(
                _ => new Messenger(),
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<IEventBus>(
                container => new EventBus(container.Resolve<IMessenger>()),
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<FeatureScopeFactory>(
                container => new FeatureScopeFactory(container),
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<ISaveService>(
                _ => new ES3SaveService(),
                Lifetime.Singleton,
                Resolution.Lazy);
        }
    }
}
