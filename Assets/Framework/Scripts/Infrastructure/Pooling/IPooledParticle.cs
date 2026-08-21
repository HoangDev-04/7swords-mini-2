using System;
using UnityEngine;

namespace Framework.Infrastructure.Pooling
{
    public interface IPooledParticle
    {
        void SetReleaseCallback(Action<GameObject> onRelease);
    }
}
