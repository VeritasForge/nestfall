using NUnit.Framework;

namespace Colony.Core.Tests
{
    public class HealthTests
    {
        [Test]
        public void Damage_reduces_and_clamps_at_zero()
        {
            var h = new Health(100);
            h.Damage(30);
            Assert.AreEqual(70, h.Current);
            h.Damage(1000);
            Assert.AreEqual(0, h.Current);
            Assert.IsTrue(h.IsDead);
        }

        [Test]
        public void Died_fires_exactly_once()
        {
            var h = new Health(50);
            int n = 0;
            h.Died += () => n++;
            h.Damage(50);
            h.Damage(50);
            h.Damage(1);
            Assert.AreEqual(1, n);
        }

        [Test]
        public void Non_positive_damage_is_ignored()
        {
            var h = new Health(100);
            h.Damage(0);
            h.Damage(-5);
            Assert.AreEqual(100, h.Current);
        }

        [Test]
        public void Heal_clamps_at_max_and_does_nothing_when_dead()
        {
            var h = new Health(100);
            h.Damage(10);
            h.Heal(50);
            Assert.AreEqual(100, h.Current);
            h.Damage(100);
            h.Heal(50);
            Assert.AreEqual(0, h.Current);
        }
    }
}
