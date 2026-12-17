using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 미니맵: 구역의 벽·기둥·상자(바닥·천장·문·트리거는 뺀다)를 사각형으로 읽어, 레이더 원 안에 내 자리를 가운데·보는 쪽을 위로 그린다.
    public class ZoneMapTests
    {
        GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("TestRoot");

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        ZoneLayout MakeZone(float floorY)
        {
            var zone = new GameObject("Zone").AddComponent<ZoneLayout>();
            zone.transform.SetParent(_root.transform);
            var entry = new GameObject("Entry").transform;
            entry.SetParent(zone.transform);
            entry.position = new Vector3(0f, floorY, 0f);
            TestRig.SetField(zone, "entry", entry);
            return zone;
        }

        BoxCollider Box(ZoneLayout zone, string name, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(zone.transform);
            box.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            box.transform.localScale = size;
            return box;
        }

        [Test]
        public void Footprints_skip_floor_and_ceiling()
        {
            var zone = MakeZone(10f);
            Box(zone, "Floor", new Vector3(0f, 9.9f, 0f), new Vector3(20f, 0.2f, 20f));
            Box(zone, "Wall", new Vector3(3f, 12f, 4f), new Vector3(6f, 4f, 0.5f));
            Box(zone, "Ceiling", new Vector3(0f, 16f, 0f), new Vector3(20f, 0.2f, 20f));
            Box(zone, "Trigger", new Vector3(0f, 11f, 0f), new Vector3(4f, 2f, 4f)).isTrigger = true;
            var panel = Box(zone, "Panel", new Vector3(0f, 12f, 10f), new Vector3(4f, 4f, 0.3f));   // 문짝은 빠진다
            var doorObject = new GameObject("Exit Door");
            doorObject.SetActive(false);
            doorObject.transform.SetParent(zone.transform);
            TestRig.SetField(doorObject.AddComponent<Door>(), "panel", panel.transform);
            panel.transform.SetParent(doorObject.transform, true);
            doorObject.SetActive(true);

            var rects = ZoneMap.Footprints(zone);
            Assert.AreEqual(1, rects.Count);
            Assert.AreEqual(new Vector2(3f, 4f), rects[0].Center);
            Assert.AreEqual(new Vector2(6f, 0.5f), rects[0].Size);
            Assert.AreEqual(0f, rects[0].Yaw, 0.01f);
        }

        [Test]
        public void Footprints_keep_rotation()
        {
            var zone = MakeZone(0f);
            Box(zone, "Pillar", new Vector3(-2f, 1.5f, 5f), new Vector3(1f, 3f, 2f), 30f);
            var rects = ZoneMap.Footprints(zone);
            Assert.AreEqual(1, rects.Count);
            Assert.AreEqual(30f, rects[0].Yaw, 0.01f);
            Assert.AreEqual(new Vector2(1f, 2f), rects[0].Size);
        }

        static GameObject Round(ZoneLayout zone, PrimitiveType type, Vector3 center, Vector3 scale)
        {
            var part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(zone.transform);
            part.transform.position = center;
            part.transform.localScale = scale;
            return part;
        }

        [Test]
        public void Footprints_read_round_pillars_and_skip_creatures()
        {
            var zone = MakeZone(0f);
            Round(zone, PrimitiveType.Cylinder, new Vector3(-7f, 2f, 12f), new Vector3(2.5f, 2f, 2.5f));   // 보스 구역 기둥
            Round(zone, PrimitiveType.Sphere, new Vector3(8f, 1.3f, 34.4f), new Vector3(2.6f, 2.6f, 1.6f)); // 둥지 구멍
            Round(zone, PrimitiveType.Sphere, new Vector3(0f, 6f, 0f), new Vector3(1f, 1f, 1f));            // 천장 장식은 빠진다
            Round(zone, PrimitiveType.Capsule, new Vector3(3f, 1f, 3f), Vector3.one).AddComponent<Damageable>(); // 적 몸은 빠진다

            var rects = ZoneMap.Footprints(zone);
            Assert.AreEqual(2, rects.Count);
            Assert.IsTrue(rects[0].Round);
            Assert.AreEqual(new Vector2(-7f, 12f), rects[0].Center);
            Assert.AreEqual(2.5f, rects[0].Size.x, 0.01f);
            Assert.AreEqual(2.5f, rects[0].Size.y, 0.01f);
            Assert.IsTrue(rects[1].Round);
            Assert.AreEqual(2.6f, rects[1].Size.x, 0.01f);
            Assert.AreEqual(1.6f, rects[1].Size.y, 0.01f);
        }

        [Test]
        public void Footprints_boxes_are_not_round()
        {
            var zone = MakeZone(0f);
            Box(zone, "Wall", new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.5f));
            Assert.IsFalse(ZoneMap.Footprints(zone)[0].Round);
        }

        Hud MakeHud(out Player player, Vector3 at)
        {
            player = TestRig.MakePlayer(_root.transform, at);
            player.SetControlEnabled(false);
            var hud = new GameObject("Hud").AddComponent<Hud>();
            hud.transform.SetParent(_root.transform);
            var loop = new GameObject("Game").AddComponent<GameLoop>();
            loop.transform.SetParent(_root.transform);
            loop.RestartAction = () => { };
            loop.Begin(player, hud);
            return hud;
        }

        [UnityTest]
        public IEnumerator Minimap_draws_the_zone_walls()
        {
            var zone = TestRig.MakeZone(_root.transform);
            var hud = MakeHud(out _, zone.PlayerStart.position);
            yield return null;
            Assert.AreEqual(0, hud.MinimapWallCount);
            Assert.IsFalse(hud.MinimapExitVisible);
            hud.SetMapZone(zone);
            yield return null;
            int walls = ZoneMap.Footprints(zone).Count;
            Assert.Greater(walls, 0);
            Assert.AreEqual(walls, hud.MinimapWallCount);
            Assert.IsTrue(hud.MinimapExitVisible);
            Assert.AreEqual(0, hud.MinimapRoundCount);
            Round(zone, PrimitiveType.Cylinder, zone.PlayerStart.position + new Vector3(2f, 1f, 2f), Vector3.one);
            hud.SetMapZone(zone);
            Assert.AreEqual(walls + 1, hud.MinimapWallCount);
            Assert.AreEqual(1, hud.MinimapRoundCount);
            hud.SetMapZone(null);
            Assert.AreEqual(0, hud.MinimapWallCount);
            Assert.IsFalse(hud.MinimapExitVisible);
        }

        [UnityTest]
        public IEnumerator Minimap_drops_the_corridor_cap_when_the_corridor_opens()
        {
            var zone = TestRig.MakeZone(_root.transform);
            var hud = MakeHud(out _, zone.PlayerStart.position);
            hud.SetMapZone(zone);
            yield return null;
            int walls = hud.MinimapWallCount;
            zone.OpenCorridor();                       // 다음 구역이 붙어 통로 끝 판이 치워진다
            yield return null;
            Assert.AreEqual(walls - 1, hud.MinimapWallCount);
        }

        [UnityTest]
        public IEnumerator Minimap_turns_with_the_player()
        {
            var zone = TestRig.MakeZone(_root.transform);
            var hud = MakeHud(out var player, zone.PlayerStart.position);
            hud.SetMapZone(zone);
            yield return null;
            Assert.AreEqual(0f, hud.MinimapRotation, 0.01f);
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            yield return null;
            Assert.AreEqual(90f, hud.MinimapRotation, 0.01f);
        }
    }
}
