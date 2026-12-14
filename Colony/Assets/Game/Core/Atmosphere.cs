namespace Colony.Core
{
    public enum AtmosphereKind { Emergency, Spreading, Nest, Core }

    // 깊이별 분위기: 판에서 몇 번째 구역인지로 정한다(구역 모양과 상관없이 같은 모양이 앞에 나오면 비상등, 뒤에 나오면 둥지).
    // 9구역 기준 1~4 비상등, 5~6 번짐, 7~9 둥지, 그 뒤(둥지 중심) 둥지 중심. 구역 수가 다르면 비율로 나눈다.
    public static class Atmosphere
    {
        public static AtmosphereKind For(int depth, int zoneCount)
        {
            if (depth > zoneCount) return AtmosphereKind.Core;
            if (depth * 9 <= zoneCount * 4) return AtmosphereKind.Emergency;
            if (depth * 9 <= zoneCount * 6) return AtmosphereKind.Spreading;
            return AtmosphereKind.Nest;
        }
    }
}
