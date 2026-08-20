using Code.Presentation;
using Code.Presentation.Map;
using Code.Presentation.Run;
using Code.Presentation.Soldier;
using Reflex.Core;
using UnityEngine;
using Lifetime = Reflex.Enums.Lifetime;
using Resolution = Reflex.Enums.Resolution;

namespace Code.Installers
{
    public sealed class GameInstaller : MonoBehaviour, IInstaller
    {
        [SerializeField] private RunConfig _runConfig = null!;
        [SerializeField] private SoldierConfig _soldierConfig = null!;
        [SerializeField] private MapGenerationConfig _mapGenConfig = null!;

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
        }
    }
}
