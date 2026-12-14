using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Colony.Core.Tests
{
    // 보급품 카드 뽑기: 서로 다른 강화 3장, 최대 중첩에 닿은 강화는 빼고, 남은 게 적으면 남은 만큼.
    public class UpgradeDeckTests
    {
        static readonly Dictionary<UpgradeId, int> None = new Dictionary<UpgradeId, int>();

        [Test]
        public void Catalog_has_fifteen_upgrades_and_all_are_offered()
        {
            Assert.AreEqual(15, UpgradeCatalog.All.Count);
            Assert.AreEqual(15, UpgradeCatalog.All.Select(u => u.Id).Distinct().Count());
            Assert.AreEqual(15, UpgradeCatalog.Available.Count);
            Assert.AreEqual("고속탄", UpgradeCatalog.Get(UpgradeId.HighVelocityRounds).Title);
            Assert.AreEqual(3, UpgradeCatalog.Get(UpgradeId.HighVelocityRounds).MaxStacks);
            Assert.AreEqual(UpgradeGroup.Survival, UpgradeCatalog.Get(UpgradeId.FirstAid).Group);
        }

        [Test]
        public void Draws_three_distinct_upgrades()
        {
            var deck = new UpgradeDeck(UpgradeCatalog.All, 1);
            for (int round = 0; round < 20; round++)
            {
                var cards = deck.Draw(3, None);
                Assert.AreEqual(3, cards.Count);
                Assert.AreEqual(3, cards.Select(c => c.Id).Distinct().Count());
            }
        }

        [Test]
        public void Skips_upgrades_at_their_max_stacks()
        {
            var owned = UpgradeCatalog.All.ToDictionary(u => u.Id, u => u.MaxStacks);
            owned[UpgradeId.ExtendedMagazine] = 1;   // 최대 2 중 1
            owned.Remove(UpgradeId.LightGear);        // 아직 없음
            var deck = new UpgradeDeck(UpgradeCatalog.All, 3);
            var cards = deck.Draw(3, owned);
            CollectionAssert.AreEquivalent(new[] { UpgradeId.ExtendedMagazine, UpgradeId.LightGear }, cards.Select(c => c.Id));
        }

        [Test]
        public void Returns_fewer_when_the_pool_runs_out()
        {
            var pool = new[] { UpgradeCatalog.Get(UpgradeId.Leech), UpgradeCatalog.Get(UpgradeId.FirstAid) };
            Assert.AreEqual(2, new UpgradeDeck(pool, 1).Draw(3, None).Count);
            var maxed = new Dictionary<UpgradeId, int> { [UpgradeId.Leech] = 3, [UpgradeId.FirstAid] = 2 };
            Assert.AreEqual(0, new UpgradeDeck(pool, 1).Draw(3, maxed).Count);
        }

        [Test]
        public void Different_seeds_offer_different_cards()
        {
            var a = new UpgradeDeck(UpgradeCatalog.All, 1).Draw(3, None).Select(c => c.Id);
            var b = new UpgradeDeck(UpgradeCatalog.All, 2).Draw(3, None).Select(c => c.Id);
            CollectionAssert.AreNotEqual(a, b);
            var again = new UpgradeDeck(UpgradeCatalog.All, 1).Draw(3, None).Select(c => c.Id);
            CollectionAssert.AreEqual(a, again);                  // 같은 시드면 같은 카드
        }

        [Test]
        public void Draw_with_exclusions_prefers_other_cards()
        {
            var deck = new UpgradeDeck(UpgradeCatalog.All, 9);
            var first = deck.Draw(3, None);
            var again = deck.Draw(3, None, first);
            Assert.AreEqual(3, again.Count);
            foreach (var card in again) CollectionAssert.DoesNotContain(first, card);
        }

        [Test]
        public void Exclusions_give_way_when_too_few_cards_remain()
        {
            var pool = new[] { UpgradeCatalog.All[0], UpgradeCatalog.All[1], UpgradeCatalog.All[2], UpgradeCatalog.All[3] };
            var deck = new UpgradeDeck(pool, 1);
            var first = deck.Draw(3, None);
            var again = deck.Draw(3, None, first);
            Assert.AreEqual(3, again.Count);                                  // 4장뿐이면 겹치더라도 3장을 준다
            CollectionAssert.AllItemsAreUnique(again);
            CollectionAssert.Contains(again, pool.First(card => !first.Contains(card)));
        }
    }
}
