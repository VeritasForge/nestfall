using NUnit.Framework;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 크기에 맞춰 무늬가 반복되는 상자 메시: 늘린 상자에서도 재질의 무늬가 tileMeters마다 한 번 반복된다(늘어나지 않음).
    // 메시는 1×1×1 상자이고 크기는 transform이 맡는다.
    public class BoxUvTests
    {
        static Rect FaceUv(Mesh mesh, Vector3 normal)
        {
            float minU = float.MaxValue, minV = float.MaxValue, maxU = float.MinValue, maxV = float.MinValue;
            var normals = mesh.normals;
            var uvs = mesh.uv;
            for (int i = 0; i < normals.Length; i++)
            {
                if (Vector3.Dot(normals[i], normal) < 0.99f) continue;
                minU = Mathf.Min(minU, uvs[i].x); maxU = Mathf.Max(maxU, uvs[i].x);
                minV = Mathf.Min(minV, uvs[i].y); maxV = Mathf.Max(maxV, uvs[i].y);
            }
            return Rect.MinMaxRect(minU, minV, maxU, maxV);
        }

        [Test]
        public void Uvs_repeat_by_real_size()
        {
            var mesh = BoxUv.Make(new Vector3(4f, 2f, 1f), 2f);
            var front = FaceUv(mesh, Vector3.forward);     // 가로 4m(x), 세로 2m(y)
            Assert.AreEqual(2f, front.width, 0.001f);
            Assert.AreEqual(1f, front.height, 0.001f);
            var side = FaceUv(mesh, Vector3.right);        // 가로 1m(z), 세로 2m(y)
            Assert.AreEqual(0.5f, side.width, 0.001f);
            Assert.AreEqual(1f, side.height, 0.001f);
            var top = FaceUv(mesh, Vector3.up);            // 4m × 1m
            Assert.AreEqual(2f, Mathf.Max(top.width, top.height), 0.001f);
            Assert.AreEqual(0.5f, Mathf.Min(top.width, top.height), 0.001f);
        }

        [Test]
        public void Mesh_keeps_the_unit_cube_shape()
        {
            var mesh = BoxUv.Make(new Vector3(4f, 2f, 1f), 2f);
            Assert.AreEqual(24, mesh.vertexCount);
            Assert.AreEqual(36, mesh.triangles.Length);
            Assert.AreEqual(Vector3.one, mesh.bounds.size);
            Assert.AreEqual(mesh.vertexCount, mesh.tangents.Length);
            foreach (var direction in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                Assert.Greater(FaceUv(mesh, direction).width, 0f, direction.ToString());
        }
    }
}
