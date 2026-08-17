using Code.Presentation;
using Reflex.Core;
using UnityEngine;
using Lifetime = Reflex.Enums.Lifetime;
using Resolution = Reflex.Enums.Resolution;

namespace Code.Installers
{
    public sealed class GameInstaller : MonoBehaviour, IInstaller
    {
        [SerializeField] private RunConfig _runConfig = null!;

        public void InstallBindings(ContainerBuilder containerBuilder)
        {
            containerBuilder.RegisterFactory<RunConfig>(
                _ => _runConfig,
                Lifetime.Singleton,
                Resolution.Lazy);
        }
    }
}
