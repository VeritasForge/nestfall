using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 플레이어는 원점에서 z+를 보고, 적 하나가 10m 앞(z = 10)에 나와 거의 움직이지 않는다. 레이더 반경은 20m다.
    public class HudRadarTests
    {
        GameObject _root;
        Player _player;
        ZoneEncounter _encounter;
        EncounterTuning _waves;
        EnemyRoster _roster;
        EnemyTuning _enemy;
        Hud _hud;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            TestRig.MakeNavFloor(_root.transform, 40f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));
            _player.SetControlEnabled(false);

            var charger = new GameObject("Charger Template");
            charger.transform.SetParent(_root.transform);
            charger.transform.position = new Vector3(18f, 0f, -18f);
            var capsule = charger.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.5f, 0f);
            capsule.height = 1f;
            capsule.radius = 0.4f;
            var template = charger.AddComponent<EnemyCharger>();

            var spawn = new GameObject("Spawn Ahead").transform;
            spawn.SetParent(_root.transform);
            spawn.position = new Vector3(0f, 0f, 10f);

            _waves = ScriptableObject.CreateInstance<EncounterTuning>();
            _waves.spawnInterval = 0.05f;
            _waves.swarmerFirstSpeed = 0.01f;
            _enemy = ScriptableObject.CreateInstance<EnemyTuning>();
            _enemy.ammoDropChance = 0f;
            _roster = ScriptableObject.CreateInstance<EnemyRoster>();
            _roster.swarmer = template;
            _roster.swarmerTuning = _enemy;
            _encounter = new GameObject("Encounter").AddComponent<ZoneEncounter>();
            _encounter.transform.SetParent(_root.transform);
            _encounter.Configure(_waves, _roster, null, new[] { spawn });

            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.transform.SetParent(_root.transform);
            var loop = new GameObject("Game").AddComponent<GameLoop>();
            loop.transform.SetParent(_root.transform);
            loop.RestartAction = () => { };
            loop.Begin(_player, _hud);
            _hud.SetEncounter(_encounter);
            _encounter.BeginWaves(_player.Body, _player.Weapon, null, new[] { new Colony.Core.WaveSpec { Swarmers = 1 } }, 1);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_waves);
            Object.Destroy(_roster);
            Object.Destroy(_enemy);
        }

        [UnityTest]
        public IEnumerator Enemy_ahead_shows_as_one_dot_near_the_top()
        {
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, _hud.RadarDotCount);
            Vector2 dot = _hud.RadarDot(0);
            Assert.AreEqual(0f, dot.x, 0.05f);
            Assert.AreEqual(0.5f, dot.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator Dot_sits_where_the_minimap_draws_that_spot()
        {
            yield return new WaitForSeconds(0.3f);
            // 미니맵은 1m를 6픽셀(레이더 반지름 120픽셀 = 20m)로 그린다. 10m 앞의 적 점도 같은 자리(위로 60픽셀)여야 벽과 맞는다.
            Vector2 pixels = _hud.RadarDotPixels(0);
            Assert.AreEqual(0f, pixels.x, 1f);
            Assert.AreEqual(60f, pixels.y, 1f);
            foreach (var enemy in _encounter.Enemies) enemy.transform.position = new Vector3(0f, 0f, 30f);   // 반경 밖
            yield return null;
            pixels = _hud.RadarDotPixels(0);
            Assert.LessOrEqual(pixels.magnitude, 120f - 7f + 0.01f, "반경 밖이면 원 안쪽 가장자리에 붙는다");
            Assert.Greater(pixels.y, 100f);
        }

        [UnityTest]
        public IEnumerator Turning_the_player_turns_the_radar()
        {
            yield return new WaitForSeconds(0.3f);
            _player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);    // 오른쪽으로 돌면 앞의 적은 왼쪽에 보인다
            yield return null;
            Vector2 dot = _hud.RadarDot(0);
            Assert.AreEqual(-0.5f, dot.x, 0.05f);
            Assert.AreEqual(0f, dot.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator Dead_enemy_leaves_the_radar()
        {
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, _hud.RadarDotCount);
            foreach (var enemy in new List<Enemy>(_encounter.Enemies))   // 죽으면 목록에서 빠지므로 복사해서 돈다
                enemy.GetComponent<Damageable>().ApplyDamage(1000);
            yield return null;
            yield return null;
            Assert.AreEqual(0, _hud.RadarDotCount);
        }

        [UnityTest]
        public IEnumerator Records_show_as_their_own_markers()
        {
            var record = new GameObject("Record");
            record.transform.SetParent(_root.transform);
            record.transform.position = _player.transform.position + Vector3.forward * 10f;
            _hud.SetRecordMarkers(new[] { record.transform });
            yield return null;
            Assert.AreEqual(1, _hud.RecordMarkerCount);
            Assert.AreEqual(0, _hud.RadarMarkerCount);                 // 무기 상자 점과 따로 센다
            Assert.Greater(_hud.RecordMarker(0).y, 0.3f);              // 앞쪽
            Object.Destroy(record);
            yield return null;
            yield return null;
            Assert.AreEqual(0, _hud.RecordMarkerCount);                // 주운 기록은 지운다
        }
    }
}
