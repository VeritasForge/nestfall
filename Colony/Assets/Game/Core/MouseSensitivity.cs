using System;

namespace Colony.Core
{
    // 마우스 감도(마우스 1칸에 도는 각도)를 키로 조절하는 규칙. 한 번에 10%씩, 0.05~2.0 사이.
    // 화면에 보이는 값과 실제 값이 같도록 소수 둘째 자리로 맞춘다.
    public static class MouseSensitivity
    {
        public const float Min = 0.05f;
        public const float Max = 2f;
        const double StepRatio = 1.1;

        public static float Step(float current, int steps)
        {
            double next = current * Math.Pow(StepRatio, steps);
            return Clamp((float)Math.Round(next, 2));
        }

        public static float Clamp(float value) => Math.Min(Max, Math.Max(Min, value));
    }
}
