using NUnit.Framework;

namespace Colony.Core.Tests
{
    public class DashChargesTests
    {
        [Test]
        public void Starts_full_and_spends_one_per_use()
        {
            var d = new DashCharges(2, 1.5f);
            Assert.AreEqual(2, d.Available);
            Assert.IsTrue(d.TryUse());
            Assert.IsTrue(d.TryUse());
            Assert.IsFalse(d.TryUse());
            Assert.AreEqual(0, d.Available);
        }

        [Test]
        public void Recharges_one_at_a_time_and_carries_leftover_time()
        {
            var d = new DashCharges(2, 1.5f);
            d.TryUse();
            d.TryUse();
            d.Tick(1.4f);
            Assert.AreEqual(0, d.Available);
            d.Tick(0.2f);
            Assert.AreEqual(1, d.Available);
            d.Tick(1.5f);
            Assert.AreEqual(2, d.Available);
        }

        [Test]
        public void One_long_frame_never_exceeds_max()
        {
            var d = new DashCharges(2, 1.5f);
            d.TryUse();
            d.Tick(100f);
            Assert.AreEqual(2, d.Available);
        }

        [Test]
        public void Zero_recharge_time_refills_immediately()
        {
            var d = new DashCharges(2, 0f);
            d.TryUse();
            d.TryUse();
            d.Tick(0.01f);
            Assert.AreEqual(2, d.Available);
        }

        [Test]
        public void SetMax_adds_a_dash_charge_ready_to_use()
        {
            var d = new DashCharges(2, 1.5f);
            d.TryUse();
            d.SetMax(3);
            Assert.AreEqual(3, d.Max);
            Assert.AreEqual(2, d.Available);
            d.SetMax(1);
            Assert.AreEqual(1, d.Available);
        }

        [Test]
        public void SetRechargeSeconds_changes_the_refill_time()
        {
            var d = new DashCharges(2, 1.5f);
            d.SetRechargeSeconds(1.125f);
            Assert.AreEqual(1.125f, d.RechargeSeconds);
            d.TryUse();
            d.Tick(1.13f);
            Assert.AreEqual(2, d.Available);
        }
    }
}
