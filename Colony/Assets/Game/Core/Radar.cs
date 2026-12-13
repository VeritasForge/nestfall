using System;

namespace Colony.Core
{
    // 레이더 좌표 계산. 가운데가 플레이어, 위(+y)가 바라보는 방향, 반경 1이 레이더 가장자리다.
    // dx, dz는 플레이어에서 대상까지의 바닥 방향 거리(m), yawDegrees는 플레이어가 오른쪽으로 돈 각도다.
    // 반경 밖의 대상은 같은 방향의 가장자리에 붙이고 false를 돌려준다.
    public static class Radar
    {
        public static bool Project(float dx, float dz, float yawDegrees, float range, out float x, out float y)
        {
            double yaw = yawDegrees * Math.PI / 180.0;
            double cos = Math.Cos(yaw), sin = Math.Sin(yaw);
            double right = dx * cos - dz * sin;
            double ahead = dx * sin + dz * cos;
            double nx = right / range, ny = ahead / range;
            double length = Math.Sqrt(nx * nx + ny * ny);
            bool inside = length <= 1.0;
            if (!inside)
            {
                nx /= length;
                ny /= length;
            }
            x = (float)nx;
            y = (float)ny;
            return inside;
        }
    }
}
