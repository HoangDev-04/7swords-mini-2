using Code.Presentation.Soldier;
using UnityEngine;

namespace Code.Presentation.Obstacles
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class KnifeObstacle : MonoBehaviour
    {
        [SerializeField] private float _rotationSpeed = 360f;
        private const float SoldierDieDuration = 0.3f;

        private void Update()
        {
            transform.Rotate(0f, 0f, _rotationSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            other.GetComponent<Code.Presentation.Soldier.Soldier>()?.Die(SoldierDieDuration);
        }
    }
}
