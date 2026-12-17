using System.Collections.Generic;
using UnityEngine;

namespace Colony.Game
{
    // 미니맵·전체 지도에 그릴 사각형 하나(월드 xz, 미터). Yaw는 y축으로 돈 각도(도, 위에서 보면 시계 방향).
    // Round면 그 사각형에 꼭 맞는 원(타원)으로 그린다(둥근 기둥, 둥지 구멍).
    public struct MapRect
    {
        public Vector2 Center;
        public Vector2 Size;
        public float Yaw;
        public bool Round;
    }

    // 구역의 벽·기둥·상자를 위에서 본 사각형·원으로 읽는다(6단계 미니맵).
    // 구역 아래의 켜진 BoxCollider와, 서 있는 CapsuleCollider·SphereCollider(둥근 기둥, 둥지 구멍) 중 트리거가 아니고,
    // 문(Door) 아래가 아니며(문짝은 움직이므로 출구 표시로 따로 그린다), 체력이 있는 것(Damageable — 적·보스 몸)이 아니고,
    // 구역 바닥(입구 높이)에서 윗면이 0.6m보다 높고 아랫면이 2.5m보다 낮은 것 — 바닥판·천장판은 빠진다.
    public static class ZoneMap
    {
        const float MinTop = 0.6f;
        const float MaxBottom = 2.5f;

        public static List<MapRect> Footprints(ZoneLayout zone)
        {
            var rects = new List<MapRect>();
            if (zone == null) return rects;
            float floor = zone.Entry != null ? zone.Entry.position.y : zone.transform.position.y;
            foreach (var box in zone.GetComponentsInChildren<BoxCollider>())
            {
                if (Skip(box)) continue;
                var t = box.transform;
                Height(box, out float bottom, out float top);
                if (top <= floor + MinTop || bottom >= floor + MaxBottom) continue;
                Vector3 center = t.TransformPoint(box.center);
                Vector3 size = Vector3.Scale(box.size, t.lossyScale);
                rects.Add(new MapRect
                {
                    Center = new Vector2(center.x, center.z),
                    Size = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.z)),
                    Yaw = t.eulerAngles.y,
                });
            }
            foreach (var collider in zone.GetComponentsInChildren<Collider>())
            {
                float radius, halfHeight;
                if (collider is CapsuleCollider capsule && capsule.direction == 1)
                {
                    radius = capsule.radius;
                    halfHeight = Mathf.Max(capsule.height * 0.5f, capsule.radius);
                }
                else if (collider is SphereCollider sphere) radius = halfHeight = sphere.radius;
                else continue;
                if (Skip(collider)) continue;
                var t = collider.transform;
                Vector3 local = collider is CapsuleCollider c ? c.center : ((SphereCollider)collider).center;
                Vector3 center = t.TransformPoint(local);
                float half = halfHeight * Mathf.Abs(t.lossyScale.y);
                if (center.y + half <= floor + MinTop || center.y - half >= floor + MaxBottom) continue;
                rects.Add(new MapRect
                {
                    Center = new Vector2(center.x, center.z),
                    Size = new Vector2(2f * radius * Mathf.Abs(t.lossyScale.x), 2f * radius * Mathf.Abs(t.lossyScale.z)),
                    Yaw = t.eulerAngles.y,
                    Round = true,
                });
            }
            return rects;
        }

        static bool Skip(Collider collider) =>
            collider.isTrigger || !collider.enabled || collider.GetComponentInParent<Door>() != null
            || collider.GetComponentInParent<Damageable>() != null;

        // 상자 여덟 모서리의 가장 낮고 높은 높이. collider.bounds는 막 옮긴 상자에서 물리 갱신 전까지 옛 자리를 주므로 쓰지 않는다.
        static void Height(BoxCollider box, out float bottom, out float top)
        {
            bottom = float.MaxValue;
            top = float.MinValue;
            Vector3 half = box.size * 0.5f;
            for (int i = 0; i < 8; i++)
            {
                var corner = box.center + new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
                float y = box.transform.TransformPoint(corner).y;
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }
        }
    }
}
