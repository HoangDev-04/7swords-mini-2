using UnityEngine;

namespace Framework.Feel
{
    public readonly struct FeelContext
    {
        public readonly Vector3 Position;
        public readonly GameObject Target;
        public readonly float Intensity;

        public FeelContext(Vector3 position, GameObject target = null, float intensity = 1f)
        {
            Position = position;
            Target = target;
            Intensity = intensity;
        }
    }
}
