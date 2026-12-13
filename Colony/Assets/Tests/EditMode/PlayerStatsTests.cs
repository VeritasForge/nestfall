using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 고른 강화를 모은 값. 퍼센트로 오르내리는 강화는 겹칠 때마다 곱해지고, 정해진 양을 더하는 강화는 더해진다.
    public class PlayerStatsTests
    {
        [Test]
        public void Starts_with_no_effect()
        {
            var stats = new PlayerStats();
            Assert.AreEqual(1f, stats.DamageMultiplier);
            Assert.AreEqual(1f, stats.FireRateMultiplier);
            Assert.AreEqual(1f, stats.MagazineMultiplier);
            Assert.AreEqual(1f, stats.ReloadTimeMultiplier);
            Assert.AreEqual(1f, stats.MoveSpeedMultiplier);
            Assert.AreEqual(0, stats.ExtraDashCharges);
            Assert.AreEqual(1f, stats.DashRechargeMultiplier);
            Assert.AreEqual(0, stats.MaxHealthBonus);
            Assert.AreEqual(1f, stats.DamageTakenMultiplier);
            Assert.AreEqual(0, stats.HealOnKill);
            Assert.AreEqual(0f, stats.HealOnClearFraction);
            Assert.AreEqual(0f, stats.AmmoDropBonus);
            Assert.AreEqual(1f, stats.MeleeDamageMultiplier);
            Assert.AreEqual(1f, stats.MeleeRangeMultiplier);
            Assert.IsFalse(stats.KillBlast);
            Assert.IsFalse(stats.DashInvulnerable);
            Assert.AreEqual(0, stats.Owned.Count);
        }

        [Test]
        public void Stacks_multiply_damage()
        {
            var stats = new PlayerStats();
            int changed = 0;
            stats.Changed += () => changed++;
            stats.Apply(UpgradeId.HighVelocityRounds);
            stats.Apply(UpgradeId.HighVelocityRounds);
            Assert.AreEqual(1.15f * 1.15f, stats.DamageMultiplier, 0.001f);
            Assert.AreEqual(2, stats.Count(UpgradeId.HighVelocityRounds));
            Assert.AreEqual(2, stats.Owned[UpgradeId.HighVelocityRounds]);
            Assert.AreEqual(2, changed);
        }

        [Test]
        public void Exoskeleton_adds_max_health()
        {
            var stats = new PlayerStats();
            stats.Apply(UpgradeId.Exoskeleton);
            stats.Apply(UpgradeId.Exoskeleton);
            Assert.AreEqual(50, stats.MaxHealthBonus);
        }

        [Test]
        public void Each_first_eight_upgrade_changes_its_value()
        {
            var stats = new PlayerStats();
            stats.Apply(UpgradeId.QuickBolt);
            stats.Apply(UpgradeId.ExtendedMagazine);
            stats.Apply(UpgradeId.LightGear);
            stats.Apply(UpgradeId.ExtraThruster);
            stats.Apply(UpgradeId.Leech);
            stats.Apply(UpgradeId.FirstAid);
            Assert.AreEqual(1.15f, stats.FireRateMultiplier, 0.001f);
            Assert.AreEqual(1.3f, stats.MagazineMultiplier, 0.001f);
            Assert.AreEqual(1.1f, stats.MoveSpeedMultiplier, 0.001f);
            Assert.AreEqual(1, stats.ExtraDashCharges);
            Assert.AreEqual(2, stats.HealOnKill);
            Assert.AreEqual(0.3f, stats.HealOnClearFraction, 0.001f);
        }
    }
}
