using System.Collections.Generic;
using UnityEngine;

namespace Colony.Game
{
    // 1×1×1 상자 메시인데, 면마다 UV를 실제 크기(size, 미터)로 맞춰 재질의 무늬가 tileMeters마다 한 번 반복된다.
    // 늘린 상자(구역의 벽·바닥)에 기본 상자 메시를 쓰면 무늬가 늘어나므로, 크기마다 이 메시를 만들어 바꿔 끼운다. 크기는 transform이 맡는다.
    public static class BoxUv
    {
        static readonly Vector3[] Normals = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };

        public static Mesh Make(Vector3 size, float tileMeters)
        {
            var vertices = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var triangles = new List<int>(36);
            foreach (var normal in Normals)
            {
                // 면 위의 두 축: 위쪽 면과 아래쪽 면은 x·z, 나머지는 가로축과 y
                Vector3 v = Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up;
                Vector3 u = Vector3.Cross(v, normal);
                float width = Mathf.Abs(Vector3.Dot(u, size)) / tileMeters;
                float height = Mathf.Abs(Vector3.Dot(v, size)) / tileMeters;
                int start = vertices.Count;
                Vector3 center = normal * 0.5f;
                vertices.Add(center - u * 0.5f - v * 0.5f);
                vertices.Add(center + u * 0.5f - v * 0.5f);
                vertices.Add(center + u * 0.5f + v * 0.5f);
                vertices.Add(center - u * 0.5f + v * 0.5f);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(width, 0f));
                uvs.Add(new Vector2(width, height));
                uvs.Add(new Vector2(0f, height));
                for (int i = 0; i < 4; i++) normals.Add(normal);
                // 앞면이 바깥(normal 쪽)을 보도록 감는 순서를 고른다
                Vector3 face = Vector3.Cross(vertices[start + 1] - vertices[start], vertices[start + 2] - vertices[start]);
                if (Vector3.Dot(face, normal) > 0f)
                    triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                else
                    triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }
            var mesh = new Mesh { name = $"BoxUv {size.x:0.##}x{size.y:0.##}x{size.z:0.##}" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
