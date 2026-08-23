using UnityEngine;

namespace Code.Presentation.Run
{
    [CreateAssetMenu(fileName = "RunConfig", menuName = "Minigame/Run Config")]
    public sealed class RunConfig : ScriptableObject
    {
        private const float MapBufferSeconds = 0.2f;

        [Header("Movement")]
        [SerializeField] private float _runSpeed = 6f;

        [Header("Jump")]
        [SerializeField] private float _jumpHeight = 2.2f;
        [SerializeField] private float _jumpHoldTime = 0.15f;
        [SerializeField, Range(0f, 1f)] private float _jumpReleaseVelocityMultiplier = 0.5f;
        [SerializeField] private float _fallGravityMultiplier = 1.5f;
        [SerializeField] private float _coyoteTime = 0.1f;
        [SerializeField] private float _jumpBufferTime = 0.1f;

        [Header("Run")]
        [SerializeField] private float _timerSeconds = 60f;

        public float RunSpeed => _runSpeed;
        public float JumpHeight => _jumpHeight;
        public float JumpHoldTime => _jumpHoldTime;
        public float JumpReleaseVelocityMultiplier => _jumpReleaseVelocityMultiplier;
        public float FallGravityMultiplier => _fallGravityMultiplier;
        public float CoyoteTime => _coyoteTime;
        public float JumpBufferTime => _jumpBufferTime;
        public float MapLength => _runSpeed * (_timerSeconds + MapBufferSeconds);
        public float TimerSeconds => _timerSeconds;

        public float JumpVelocity => Mathf.Sqrt(2f * Mathf.Abs(Physics2D.gravity.y) * _jumpHeight);

        public float MaxJumpDistance => _runSpeed * AirTime;

        private float AirTime
        {
            get
            {
                var gravity = Mathf.Abs(Physics2D.gravity.y);
                return JumpVelocity / gravity + JumpVelocity / (gravity * _fallGravityMultiplier);
            }
        }
    }
}
