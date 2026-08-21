using Code.Domain.Events;
using Framework.Feel;
using Reflex.Attributes;
using UnityEngine;

namespace Code.Presentation
{
    public sealed class FeelWiring : MonoBehaviour
    {
        [Inject] private FeelResolver _resolver = null!;

        private void Awake()
        {
            _resolver.Subscribe<HitLanded>(e => new FeelContext(e.Position, e.Target, e.Intensity));
            _resolver.Subscribe<SoldierLost>(e => new FeelContext(e.Position, e.Soldier));
            _resolver.Subscribe<SquadWipe>(_ => new FeelContext(Vector3.zero));
        }
    }
}
