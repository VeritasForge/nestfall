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
        {
            _candidates.Clear();
            foreach (var upgrade in _pool)
            {
                owned.TryGetValue(upgrade.Id, out int stacks);
                if (stacks < upgrade.MaxStacks) _candidates.Add(upgrade);
            }
            var cards = new List<UpgradeDef>(Math.Min(count, _candidates.Count));
            while (cards.Count < count && _candidates.Count > 0)
            {
                int pick = _random.Next(_candidates.Count);
                cards.Add(_candidates[pick]);
                _candidates.RemoveAt(pick);
            }
            return cards;
        }
    }
}
