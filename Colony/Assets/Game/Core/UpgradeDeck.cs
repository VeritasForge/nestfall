using System;
using System.Collections.Generic;

namespace Colony.Core
{
    // 보급품 카드 뽑기. 뽑을 때마다 서로 다른 강화를 고르고, 최대 중첩에 닿은 강화는 빼며, 남은 게 적으면 남은 만큼 준다.
    // 같은 시드면 같은 순서로 나온다(한 판 안에서는 뽑을 때마다 이어지는 순서).
    public sealed class UpgradeDeck
    {
        readonly IReadOnlyList<UpgradeDef> _pool;
        readonly Random _random;
        readonly List<UpgradeDef> _candidates = new List<UpgradeDef>();

        public UpgradeDeck(IReadOnlyList<UpgradeDef> pool, int seed)
        {
            _pool = pool;
            _random = new Random(seed);
        }

        public IReadOnlyList<UpgradeDef> Draw(int count, IReadOnlyDictionary<UpgradeId, int> owned)
            => Draw(count, owned, Array.Empty<UpgradeDef>());

        // 다시 뽑기: exclude(지금 보이는 카드)가 아닌 것부터 뽑고, 그것만으로 모자라면 exclude에서 채운다.
        public IReadOnlyList<UpgradeDef> Draw(int count, IReadOnlyDictionary<UpgradeId, int> owned, IReadOnlyCollection<UpgradeDef> exclude)
        {
            var cards = new List<UpgradeDef>(count);
            Collect(owned, exclude, wantExcluded: false);
            Take(cards, count);
            Collect(owned, exclude, wantExcluded: true);
            Take(cards, count);
            return cards;
        }

        void Collect(IReadOnlyDictionary<UpgradeId, int> owned, IReadOnlyCollection<UpgradeDef> exclude, bool wantExcluded)
        {
            _candidates.Clear();
            foreach (var upgrade in _pool)
            {
                owned.TryGetValue(upgrade.Id, out int stacks);
                if (stacks >= upgrade.MaxStacks) continue;
                bool excluded = false;
                foreach (var other in exclude) excluded |= other == upgrade;
                if (excluded == wantExcluded) _candidates.Add(upgrade);
            }
        }

        void Take(List<UpgradeDef> cards, int count)
        {
            while (cards.Count < count && _candidates.Count > 0)
            {
                int pick = _random.Next(_candidates.Count);
                cards.Add(_candidates[pick]);
                _candidates.RemoveAt(pick);
            }
        }
    }
}
