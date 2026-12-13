using Colony.Core;
using NUnit.Framework;

namespace Colony.Core.Tests
{
    public class FireGateTests
    {
        [Test]
        public void Fires_while_aiming_and_held()
        {
            var gate = new FireGate();
            Assert.IsTrue(gate.Allow(aiming: true, fireHeld: true, lockedThisFrame: false));
        }

        [Test]
        public void Does_not_fire_while_the_cursor_is_free()
        {
            var gate = new FireGate();
            Assert.IsFalse(gate.Allow(aiming: false, fireHeld: true, lockedThisFrame: false));
        }

        [Test]
        public void Click_that_grabs_the_mouse_does_not_fire_until_released()
        {
            var gate = new FireGate();
            Assert.IsFalse(gate.Allow(aiming: true, fireHeld: true, lockedThisFrame: true));    // 잡는 클릭
            Assert.IsFalse(gate.Allow(aiming: true, fireHeld: true, lockedThisFrame: false));   // 누른 채
            Assert.IsFalse(gate.Allow(aiming: true, fireHeld: false, lockedThisFrame: false));  // 뗌
            Assert.IsTrue(gate.Allow(aiming: true, fireHeld: true, lockedThisFrame: false));    // 다시 누름
        }
    }
}
