using Framework.Domain.Events;
using UnityEngine;

namespace Code.Domain.Events
{
    public readonly struct HitLanded : IGameEvent
    {
        public readonly Vector3 Position;
        public readonly GameObject Target;
        public readonly float Intensity;

        public HitLanded(Vector3 position, GameObject target, float intensity = 1f)
        {
            Position = position;
            Target = target;
            Intensity = intensity;
        }
    }
}
