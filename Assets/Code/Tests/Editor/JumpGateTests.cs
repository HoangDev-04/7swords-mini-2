using Code.Domain;
using NUnit.Framework;

namespace Code.Tests.Editor
{
    public sealed class JumpGateTests
    {
        private const float Coyote = 0.1f;
        private const float Buffer = 0.1f;

        [Test]
        public void PressWhileGrounded_Jumps()
        {
            var gate = new JumpGate(Coyote, Buffer);
            gate.Tick(0.02f, grounded: true);
            gate.Press();
            gate.Tick(0.02f, grounded: true);

            Assert.IsTrue(gate.TryConsumeJump());
        }

        [Test]
        public void PressAfterCoyoteExpired_DoesNotJump()
        {
            var gate = new JumpGate(Coyote, Buffer);
            gate.Tick(0.02f, grounded: true);
            gate.Tick(0.12f, grounded: false);
            gate.Press();
            gate.Tick(0.02f, grounded: false);

            Assert.IsFalse(gate.TryConsumeJump());
        }

        [Test]
        public void PressWithinCoyote_AfterLeavingEdge_Jumps()
        {
            var gate = new JumpGate(Coyote, Buffer);
            gate.Tick(0.02f, grounded: true);
            gate.Tick(0.05f, grounded: false);
            gate.Press();

            Assert.IsTrue(gate.TryConsumeJump());
        }

        [Test]
        public void PressMidAir_LandingWithinBuffer_Jumps()
        {
            var gate = new JumpGate(Coyote, Buffer);
            gate.Tick(0.02f, grounded: false);
            gate.Press();
            gate.Tick(0.05f, grounded: false);
            gate.Tick(0.02f, grounded: true);

            Assert.IsTrue(gate.TryConsumeJump());
        }

        [Test]
        public void PressMidAir_BufferExpiredBeforeLanding_DoesNotJump()
        {
            var gate = new JumpGate(Coyote, Buffer);
            gate.Tick(0.02f, grounded: false);
            gate.Press();
            gate.Tick(0.2f, grounded: false);
            gate.Tick(0.02f, grounded: true);

            Assert.IsFalse(gate.TryConsumeJump());
        }

        [Test]
        public void ConsumeTwice_SecondConsumeFails_NoDoubleJump()
        {
            var gate = new JumpGate(Coyote, Buffer);
            gate.Tick(0.02f, grounded: true);
            gate.Press();

            Assert.IsTrue(gate.TryConsumeJump());
            Assert.IsFalse(gate.TryConsumeJump());
        }
    }
}
