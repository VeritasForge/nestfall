using System;

namespace Colony.Core
{
    // 구역 깊이에 따라 떼 생물의 빠르기를 정한다(웨이브의 수는 EncounterPlan).
    public static class WaveSchedule
    {
        // 첫 웨이브는 first로 느리게 시작해 웨이브마다 addPerWave씩 빨라지고 max에서 멈춘다.
        public static float EnemySpeed(int wave, float first, float addPerWave, float max)
        {
            int index = Math.Max(1, wave) - 1;
            return Math.Min(max, first + addPerWave * index);
        }
    }
}
