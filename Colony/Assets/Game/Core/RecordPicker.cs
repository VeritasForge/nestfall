using System.Collections.Generic;

namespace Colony.Core
{
    // 이번 판에 놓을 기록 조각을 고른다: 아직 못 찾은 것 중 번호가 앞선 것부터 count개(오름차순).
    // 번호 순서대로 읽으면 이야기가 드러나도록 썼기 때문이다. 남은 게 적으면 남은 만큼.
    public static class RecordPicker
    {
        public static IReadOnlyList<int> Pick(IReadOnlyCollection<int> found, int total, int count)
        {
            var known = new HashSet<int>(found);
            var picked = new List<int>(count);
            for (int id = 1; id <= total && picked.Count < count; id++)
                if (!known.Contains(id)) picked.Add(id);
            return picked;
        }
    }
}
