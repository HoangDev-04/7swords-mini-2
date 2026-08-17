using Reflex.Attributes;
using UnityEngine;

namespace Code.Presentation
{
    public sealed class PlayerRunner : MonoBehaviour
    {
        [Inject] private RunConfig _config = null!;

        private Rigidbody2D _body = null!;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.freezeRotation = true;
        }

        private void FixedUpdate()
        {
            var velocity = _body.linearVelocity;
            velocity.x = _config.RunSpeed;
            _body.linearVelocity = velocity;
        }
    }
}
