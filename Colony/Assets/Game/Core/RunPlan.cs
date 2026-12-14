using System;
using System.Collections.Generic;

namespace Colony.Core
{
    // 한 판의 계획: 구역 모양의 순서, 무기 상자와 기록 조각이 놓일 구역. 같은 시드면 같은 판이 나온다.
    public sealed class RunPlan
    {
        public int Seed { get; }
        public IReadOnlyList<int> ZoneOrder { get; }   // 깊이 1부터의 구역 모양 번호
        public int ShotgunDepth { get; }               // 산탄총 상자가 놓일 구역(2~4)
        public int LauncherDepth { get; }              // 유탄 발사기 상자가 놓일 구역(5~7)

        RunPlan(int seed, int[] order, int shotgun, int launcher)
        {
            Seed = seed;
            ZoneOrder = order;
            ShotgunDepth = shotgun;
            LauncherDepth = launcher;
        }

        // 모양 번호를 섞은 묶음을 이어 붙여 zonesPerRun개를 채운다. 모양이 충분하면 모두 다른 모양이고,
        // 모자라면 묶음마다 한 번씩 나오되 묶음 경계에서 같은 모양이 연달아 나오지 않게 한다.
        public static RunPlan Create(int seed, int shapeCount, int zonesPerRun = 9)
        {
            if (shapeCount < 1) throw new ArgumentOutOfRangeException(nameof(shapeCount));
            if (zonesPerRun < 1) throw new ArgumentOutOfRangeException(nameof(zonesPerRun));
            var random = new Random(seed);
            var order = new List<int>(zonesPerRun);
            var batch = new int[shapeCount];
            while (order.Count < zonesPerRun)
            {
                for (int i = 0; i < batch.Length; i++) batch[i] = i;
                for (int i = batch.Length - 1; i > 0; i--) Swap(batch, i, random.Next(i + 1));
                if (order.Count > 0 && batch.Length > 1 && batch[0] == order[order.Count - 1])
                    Swap(batch, 0, 1 + random.Next(batch.Length - 1));
                for (int i = 0; i < batch.Length && order.Count < zonesPerRun; i++) order.Add(batch[i]);
            }
            int shotgun = random.Next(2, 5);
            int launcher = random.Next(5, 8);
            return new RunPlan(seed, order.ToArray(), shotgun, launcher);
        }

        // 깊이 depth 구역의 무기 자리 spotCount곳 중 어디에 상자를 놓을지. 자리가 없으면 -1.
        public int WeaponSpotPick(int depth, int spotCount)
        {
            if (spotCount <= 0) return -1;
            return new Random(unchecked(Seed * 397 + depth)).Next(spotCount);
        }

        // 기록 조각을 놓을 깊이 count곳: 무기 상자가 없는 깊이 중 서로 다른 곳을 시드로 고르고 오름차순으로 준다.
        // 놓을 수 있는 깊이가 모자라면 있는 만큼만.
        public IReadOnlyList<int> RecordDepths(int count)
        {
            var candidates = new List<int>();
            for (int depth = 1; depth <= ZoneOrder.Count; depth++)
                if (depth != ShotgunDepth && depth != LauncherDepth) candidates.Add(depth);
            var random = new Random(unchecked(Seed * 7919 + 13));
            var picked = new List<int>(count);
            while (picked.Count < count && candidates.Count > 0)
            {
                int index = random.Next(candidates.Count);
                picked.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
            picked.Sort();
            return picked;
        }

        static void Swap(int[] items, int a, int b)
        {
            int keep = items[a];
            items[a] = items[b];
            items[b] = keep;
        }
    }
}
