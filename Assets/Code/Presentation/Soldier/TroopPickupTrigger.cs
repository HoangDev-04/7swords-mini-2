using UnityEngine;

namespace Code.Presentation.Soldier
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class TroopPickupTrigger : MonoBehaviour
    {
        private SoldierSquad _squad = null!;

        public void Init(SoldierSquad squad)
        {
            _squad = squad;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Soldier soldier = other.GetComponentInParent<Soldier>();
            if (soldier != null && soldier.IsIdle)
            {
                _squad.TryPickUp(soldier);
            }
        }
    }
}
