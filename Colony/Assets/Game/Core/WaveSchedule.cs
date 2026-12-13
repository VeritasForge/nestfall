using System;

namespace Colony.Core
{
    // 웨이브 번호에 따라 나올 적의 수와 빠르기를 정한다.
    public static class WaveSchedule
    {
        public static int EnemyCount(int wave, int first, int addPerWave, int cap)
        {
            int index = Math.Max(1, wave) - 1;
            long count = (long)first + (long)addPerWave * index;
            return (int)Math.Max(0, Math.Min(cap, count));
        }

        // 첫 웨이브는 first로 느리게 시작해 웨이브마다 addPerWave씩 빨라지고 max에서 멈춘다.
        public static float EnemySpeed(int wave, float first, float addPerWave, float max)
        {
            int index = Math.Max(1, wave) - 1;
            return Math.Min(max, first + addPerWave * index);
        }
    }
}
