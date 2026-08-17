using UnityEngine;

namespace Code.Presentation
{
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform _target = null!;
        [SerializeField] private float _xOffset = 3f;

        private void LateUpdate()
        {
            var position = transform.position;
            position.x = _target.position.x + _xOffset;
            transform.position = position;
        }
    }
}
