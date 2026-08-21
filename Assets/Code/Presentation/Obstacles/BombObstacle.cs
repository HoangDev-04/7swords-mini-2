using Code.Presentation.Soldier;
using UnityEngine;

namespace Code.Presentation.Obstacles
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class BombObstacle : MonoBehaviour
    {
        [SerializeField] private float _destroyDelay = 0.1f;
        [SerializeField] private GameObject _explosionVfxPrefab = null!;
        private const float SoldierDieDuration = 0.3f;

        private void OnTriggerEnter2D(Collider2D other)
        {
            Code.Presentation.Soldier.Soldier? soldier = other.GetComponent<Code.Presentation.Soldier.Soldier>();
            if (soldier == null)
                return;

            GetComponent<BoxCollider2D>().enabled = false;
            soldier.Die(charred: true);
            Instantiate(_explosionVfxPrefab, transform.position, Quaternion.identity);

            Destroy(gameObject, _destroyDelay);
        }
    }
}
