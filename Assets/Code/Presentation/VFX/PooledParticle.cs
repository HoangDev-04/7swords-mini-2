using System;
using Framework.Infrastructure.Pooling;
using UnityEngine;

namespace Code.Presentation.VFX
{
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class PooledParticle : MonoBehaviour, IPooledParticle
    {
        private Action<GameObject> _onRelease;

        public void SetReleaseCallback(Action<GameObject> onRelease) => _onRelease = onRelease;

        private void OnParticleSystemStopped()
        {
            _onRelease?.Invoke(gameObject);
        }
    }
}
