using Code.Domain;
using Reflex.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Code.Presentation
{
    public sealed class PlayerJumper : MonoBehaviour
    {
        [Inject] private RunConfig _config = null!;

        [SerializeField] private InputActionReference _jumpAction = null!;

        private Rigidbody2D _body = null!;
        private JumpGate _gate = null!;
        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[1];

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _gate = new JumpGate(_config.CoyoteTime, _config.JumpBufferTime);
        }

        private void OnEnable()
        {
            _jumpAction.action.Enable();
            _jumpAction.action.performed += OnJumpPressed;
        }

        private void OnDisable()
        {
            _jumpAction.action.performed -= OnJumpPressed;
        }

        public void RequestJump()
        {
            _gate.Press();
        }

        private void OnJumpPressed(InputAction.CallbackContext context)
        {
            _gate.Press();
        }

        private void FixedUpdate()
        {
            _gate.Tick(Time.fixedDeltaTime, Grounded());

            if (_gate.TryConsumeJump())
            {
                _body.linearVelocity = new Vector2(_body.linearVelocity.x, _config.JumpVelocity);
            }

            _body.gravityScale = _body.linearVelocity.y < 0f ? _config.FallGravityMultiplier : 1f;
        }

        private bool Grounded()
        {
            return _body.Cast(Vector2.down, _groundHits, 0.05f) > 0;
        }
    }
}
