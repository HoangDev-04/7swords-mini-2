using Code.Presentation.UI;
using Framework.Domain.Contracts;
using Framework.Infrastructure.Input;
using Framework.Infrastructure.Pooling;
using Code.Presentation;
using Code.Presentation.Map;
using Code.Presentation.Run;
using Code.Presentation.Soldier;
using Framework.Feel;
using Reflex.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Lifetime = Reflex.Enums.Lifetime;
using Resolution = Reflex.Enums.Resolution;

namespace Code.Installers
{
    public sealed class GameInstaller : MonoBehaviour, IInstaller
    {
        [SerializeField] private RunConfig _runConfig = null!;
        [SerializeField] private SoldierConfig _soldierConfig = null!;
        [SerializeField] private MapGenerationConfig _mapGenConfig = null!;
        [SerializeField] private FeelMap _feelMap = null!;
        [SerializeField] private FeelPlayer _feelPlayer = null!;
        [SerializeField] private InputActionAsset _actions = null!;

        public void InstallBindings(ContainerBuilder containerBuilder)
        {
            containerBuilder.RegisterFactory<RunConfig>(
                _ => _runConfig,
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<SoldierConfig>(
                _ => _soldierConfig,
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<MapGenerationConfig>(
                _ => _mapGenConfig,
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<FeelMap>(
                _ => _feelMap,
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<IFeelPlayer>(
                _ => _feelPlayer,
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<FeelResolver>(
                container => new FeelResolver(
                    container.Resolve<Framework.Domain.Contracts.IEventBus>(),
                    container.Resolve<FeelMap>(),
                    container.Resolve<IFeelPlayer>()),
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterType(typeof(PoolService), Lifetime.Singleton, Resolution.Lazy);

            containerBuilder.RegisterFactory<TimerManager>(
                _ => new TimerManager(),
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<PauseViewModel>(
                container => new PauseViewModel(container.Resolve<IEventBus>()),
                Lifetime.Transient,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<RunEndViewModel>(
                container => new RunEndViewModel(container.Resolve<IEventBus>()),
                Lifetime.Singleton,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<RunHudViewModel>(
                container => new RunHudViewModel(container.Resolve<IEventBus>()),
                Lifetime.Transient,
                Resolution.Lazy);

            containerBuilder.RegisterFactory<InputManager>(
                _ => new InputManager(_actions),
                Lifetime.Singleton,
                Resolution.Lazy);
        }
    }
}
