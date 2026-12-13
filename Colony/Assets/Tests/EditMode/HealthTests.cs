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

        [Test]
        public void SetMax_raises_max_and_heals_by_the_given_amount()
        {
            var h = new Health(100);
            h.Damage(50);
            h.SetMax(125, 25);
            Assert.AreEqual(125, h.Max);
            Assert.AreEqual(75, h.Current);
            h.SetMax(60, 0);                    // 줄면 지금 체력도 넘지 않게
            Assert.AreEqual(60, h.Current);
            h.Damage(60);
            h.SetMax(100, 40);                  // 죽은 뒤에는 회복하지 않는다
            Assert.AreEqual(0, h.Current);
        }
    }
}
