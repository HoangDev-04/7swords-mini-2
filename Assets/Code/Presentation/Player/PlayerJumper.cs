using System;
using Code.Domain;
using Code.Presentation.Animation;
using Code.Presentation.Run;
using Reflex.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Code.Presentation.Player
{
    public sealed class PlayerJumper : MonoBehaviour
    {
        public static event Action? JumpPressed;
        public static event Action<float>? PlayerJumped;
        public static event Action<float>? PlayerJumpReleased;

        [Inject] private RunConfig _config = null!;

        [SerializeField] private InputActionReference _jumpAction = null!;

        private Rigidbody2D _body = null!;
        private JumpGate _gate = null!;
        private SpineAnimator _animator = null!;
        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[1];
        private bool _jumpHeld;
        private float _jumpHoldRemaining;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _gate = new JumpGate(_config.CoyoteTime, _config.JumpBufferTime);
            _animator = GetComponentInChildren<SpineAnimator>();
        }

        private void OnEnable()
        {
            _jumpAction.action.Enable();
            _jumpAction.action.started += OnJumpPressed;
            _jumpAction.action.canceled += OnJumpReleased;
        }

        private void OnDisable()
        {
            _jumpAction.action.started -= OnJumpPressed;
            _jumpAction.action.canceled -= OnJumpReleased;
        }

        public void RequestJump()
        {
            JumpPressed?.Invoke();
            _gate.Press();
        }

        private void OnJumpPressed(InputAction.CallbackContext context)
        {
            _jumpHeld = true;
            RequestJump();
        }

        private void OnJumpReleased(InputAction.CallbackContext context)
        {
            _jumpHeld = false;
            PlayerJumpReleased?.Invoke(_body.position.x);
            if (_body.linearVelocity.y > 0f)
            {
                _body.linearVelocity = new Vector2(_body.linearVelocity.x,
                    _body.linearVelocity.y * _config.JumpReleaseVelocityMultiplier);
            }
        }

        private void FixedUpdate()
        {
            _gate.Tick(Time.fixedDeltaTime, Grounded());

            if (_gate.TryConsumeJump())
            {
                _body.linearVelocity = new Vector2(_body.linearVelocity.x, _config.JumpVelocity);
                _jumpHoldRemaining = _config.JumpHoldTime;
                PlayerJumped?.Invoke(_body.position.x);
            }

            bool holdingJump = _jumpHeld && _jumpHoldRemaining > 0f && _body.linearVelocity.y > 0f;
            _body.gravityScale = _body.linearVelocity.y < 0f ? _config.FallGravityMultiplier : holdingJump ? 0f : 1f;
            _jumpHoldRemaining = Mathf.Max(0f, _jumpHoldRemaining - Time.fixedDeltaTime);

            if (_animator != null)
            {
                _animator.SetState(SpineAnimator.ResolveState(Grounded()));
            }
        }

        private static readonly ContactFilter2D GroundFilter = new ContactFilter2D { layerMask = 1 << 3, useLayerMask = true };

        private bool Grounded()
        {
            return _body.Cast(Vector2.down, GroundFilter, _groundHits, 0.05f) > 0;
        }
    }
}
