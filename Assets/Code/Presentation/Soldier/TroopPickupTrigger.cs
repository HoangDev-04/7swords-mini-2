using UnityEngine;

namespace Code.Presentation.Soldier
{
    [RequireComponent(typeof(CapsuleCollider2D))]
    public sealed class TroopPickupTrigger : MonoBehaviour
    {
        private SoldierSquad _squad = null!;
        private CapsuleCollider2D _collider = null!;

        public void Init(SoldierSquad squad)
        {
            _squad = squad;
            _collider = GetComponent<CapsuleCollider2D>();
        }

        private void FixedUpdate()
        {
            if (_collider == null || _squad == null) return;

            Vector2 center = transform.TransformPoint(_collider.offset);
            int count = Physics2D.OverlapCapsule(center, _collider.size, _collider.direction, 0f, _contactFilter, _results);

            for (int i = 0; i < count; i++)
            {
                Soldier? soldier = _results[i].GetComponentInParent<Soldier>();
                if (soldier != null && soldier.IsIdle)
                {
                    _squad.TryPickUp(soldier);
                }
            }
        }

        private static readonly ContactFilter2D _contactFilter = new() { useTriggers = false, layerMask = ~0 };
        private static readonly Collider2D[] _results = new Collider2D[8];
    }
}
