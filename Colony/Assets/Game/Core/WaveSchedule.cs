using System;

namespace Colony.Core
{
    // 웨이브 번호에 따라 나올 적의 수를 정한다.
    public static class WaveSchedule
    {
        public static int EnemyCount(int wave, int first, int addPerWave, int cap)
        {
            int index = Math.Max(1, wave) - 1;
            long count = (long)first + (long)addPerWave * index;
            return (int)Math.Max(0, Math.Min(cap, count));
        }
    }
}
