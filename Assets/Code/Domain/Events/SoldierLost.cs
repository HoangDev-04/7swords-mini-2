using Framework.Domain.Events;
using UnityEngine;

namespace Code.Domain.Events
{
    public readonly struct SoldierLost : IGameEvent
    {
        public readonly Vector3 Position;
        public readonly GameObject Soldier;

        public SoldierLost(Vector3 position, GameObject soldier)
        {
            Position = position;
            Soldier = soldier;
        }
    }
}
