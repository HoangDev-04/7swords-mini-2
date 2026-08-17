namespace Code.Domain
{
    public sealed class JumpGate
    {
        private readonly float _coyoteTime;
        private readonly float _bufferTime;
        private float _coyoteRemaining;
        private float _bufferRemaining;

        public JumpGate(float coyoteTime, float bufferTime)
        {
            _coyoteTime = coyoteTime;
            _bufferTime = bufferTime;
        }

        public void Tick(float deltaTime, bool grounded)
        {
            if (grounded)
            {
                _coyoteRemaining = _coyoteTime;
            }
            else
            {
                _coyoteRemaining = Max(_coyoteRemaining - deltaTime);
            }

            _bufferRemaining = Max(_bufferRemaining - deltaTime);
        }

        public void Press()
        {
            _bufferRemaining = _bufferTime;
        }

        public bool TryConsumeJump()
        {
            if (_bufferRemaining <= 0f || _coyoteRemaining <= 0f)
            {
                return false;
            }

            _bufferRemaining = 0f;
            _coyoteRemaining = 0f;
            return true;
        }

        private static float Max(float value)
        {
            return value < 0f ? 0f : value;
        }
    }
}
