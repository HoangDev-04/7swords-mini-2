using UnityEngine;

namespace Code.Presentation
{
    [CreateAssetMenu(fileName = "RunConfig", menuName = "Minigame/Run Config")]
    public sealed class RunConfig : ScriptableObject
    {
        [SerializeField] private float _runSpeed = 6f;
        [SerializeField] private float _jumpHeight = 2.2f;
        [SerializeField] private float _fallGravityMultiplier = 1.5f;
        [SerializeField] private float _coyoteTime = 0.1f;
        [SerializeField] private float _jumpBufferTime = 0.1f;

        public float RunSpeed => _runSpeed;
        public float JumpHeight => _jumpHeight;
        public float FallGravityMultiplier => _fallGravityMultiplier;
        public float CoyoteTime => _coyoteTime;
        public float JumpBufferTime => _jumpBufferTime;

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
