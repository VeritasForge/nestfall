using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;

namespace Colony.Game.Tests
{
    // 전체 지도: 판에서 M을 누르는 동안만 보인다(메뉴·쓰러짐·조작 꺼짐이면 닫힘). 위에 구역 칸 줄, 아래에 지금 구역 전체.
    public class MapScreenTests : InputTestFixture
    {
        Keyboard _keyboard;
        GameObject _root;
        Player _player;
        RunDirector _director;
        MapScreen _map;
        EncounterTuning _tuning;
        EnemyRoster _roster;
        EnemyTuning _swarmer;
        WeaponTuning _shotgun;
        BossTuning _bossTuning;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, -50f));
            var shapes = new ZoneLayout[3];
            for (int i = 0; i < shapes.Length; i++) shapes[i] = TestRig.MakeZone(_root.transform);
            _swarmer = ScriptableObject.CreateInstance<EnemyTuning>();
            var template = new GameObject("Swarmer Template");
            template.transform.SetParent(_root.transform);
            template.transform.position = new Vector3(900f, 0f, 900f);
            template.AddComponent<CapsuleCollider>();
            _roster = ScriptableObject.CreateInstance<EnemyRoster>();
            _roster.swarmer = template.AddComponent<EnemyCharger>();
            _roster.swarmerTuning = _swarmer;
            _tuning = ScriptableObject.CreateInstance<EncounterTuning>();
            var hud = new GameObject("Hud").AddComponent<Hud>();
            hud.transform.SetParent(_root.transform);
            var loop = new GameObject("Game").AddComponent<GameLoop>();
            loop.transform.SetParent(_root.transform);
            loop.RestartAction = () => { };
            loop.Begin(_player, hud);
            var supplies = new GameObject("Supplies").AddComponent<SupplyScreen>();
            supplies.transform.SetParent(_root.transform);
            var ending = new GameObject("Ending").AddComponent<EndingScreen>();
            ending.transform.SetParent(_root.transform);
            _shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            var cacheTemplate = WeaponCacheTests.MakeCache(_root.transform, new Vector3(900f, 0f, -900f));
            cacheTemplate.gameObject.SetActive(false);
            _bossTuning = ScriptableObject.CreateInstance<BossTuning>();

            var holder = new GameObject("Run");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            _director = holder.AddComponent<RunDirector>();
            TestRig.SetField(_director, "player", _player);
            TestRig.SetField(_director, "hud", hud);
            TestRig.SetField(_director, "loop", loop);
            TestRig.SetField(_director, "supplies", supplies);
            TestRig.SetField(_director, "ending", ending);
            TestRig.SetField(_director, "shotgun", _shotgun);
            TestRig.SetField(_director, "cachePrefab", cacheTemplate);
            TestRig.SetField(_director, "recordPrefab", RunDirectorTests.MakeRecordTemplate(_root.transform));
            TestRig.SetField(_director, "shapes", shapes);
            TestRig.SetField(_director, "nestCore", RunDirectorTests.MakeNestCore(_root.transform, _bossTuning));
            TestRig.SetField(_director, "encounterTuning", _tuning);
            TestRig.SetField(_director, "roster", _roster);
            TestRig.SetField(_director, "zonesPerRun", 3);
            TestRig.SetField(_director, "autoStart", false);
            holder.SetActive(true);

            var mapHolder = new GameObject("Map");
            mapHolder.SetActive(false);
            mapHolder.transform.SetParent(_root.transform);
            _map = mapHolder.AddComponent<MapScreen>();
            TestRig.SetField(_map, "player", _player);
            TestRig.SetField(_map, "run", _director);
            mapHolder.SetActive(true);
            _director.Begin(1);
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_tuning);
            Object.Destroy(_roster);
            Object.Destroy(_swarmer);
            Object.Destroy(_shotgun);
            Object.Destroy(_bossTuning);
            Time.timeScale = 1f;
            RunHandoff.LastResult = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Map_shows_only_while_m_is_held()
        {
            yield return null;
            Assert.IsFalse(_map.Showing);
            Press(_keyboard.mKey);
            yield return null;
            yield return null;
            Assert.IsTrue(_map.Showing);
            Release(_keyboard.mKey);
            yield return null;
            yield return null;
            Assert.IsFalse(_map.Showing);
        }

        [UnityTest]
        public IEnumerator Map_hides_in_menus_and_after_death()
        {
            Press(_keyboard.mKey);
            yield return null;
            yield return null;
            Assert.IsTrue(_map.Showing);
            _player.SetMenuOpen(true);
            yield return null;
            Assert.IsFalse(_map.Showing);
            _player.SetMenuOpen(false);
            yield return null;
            Assert.IsTrue(_map.Showing);
            _player.SetControlEnabled(false);              // 쓰러지면 조작이 꺼진다
            yield return null;
            Assert.IsFalse(_map.Showing);
            Release(_keyboard.mKey);
        }

        [Test]
        public void Strip_marks_past_current_and_left()
        {
            Assert.AreEqual("1✓ 2✓ 3● 4 5 6 7 8 9 둥지 중심", MapScreen.Strip(3, 9));
            Assert.AreEqual("1● 2 3 둥지 중심", MapScreen.Strip(1, 3));
            Assert.AreEqual("1✓ 2✓ 3✓ 둥지 중심●", MapScreen.Strip(4, 3));
        }

        [UnityTest]
        public IEnumerator Map_redraws_when_the_corridor_opens()
        {
            Press(_keyboard.mKey);
            yield return null;
            yield return null;
            int walls = _map.WallCount;
            _director.CurrentZone.OpenCorridor();
            yield return null;
            Assert.AreEqual(walls - 1, _map.WallCount);
            Release(_keyboard.mKey);
        }

        [UnityTest]
        public IEnumerator Open_map_does_not_make_garbage_each_frame()
        {
            Press(_keyboard.mKey);
            yield return null;
            yield return null;
            var update = typeof(MapScreen).GetMethod("UpdateMoving",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var step = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), _map, update);
            step();                                                       // 점 그림을 처음 만드는 것은 빼고 잰다
            Assert.That(() => step(), UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
            Release(_keyboard.mKey);
        }

        [UnityTest]
        public IEnumerator Map_draws_the_current_zone()
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);   // 둥근 기둥은 원으로
            pillar.transform.SetParent(_director.CurrentZone.transform);
            pillar.transform.position = _director.CurrentZone.Entry.position + new Vector3(2f, 1f, 4f);
            Press(_keyboard.mKey);
            yield return null;
            yield return null;
            int walls = ZoneMap.Footprints(_director.CurrentZone).Count;
            Assert.Greater(walls, 0);
            Assert.AreEqual(walls, _map.WallCount);
            Assert.AreEqual(1, _map.RoundCount);
            Assert.AreEqual("1● 2 3 둥지 중심", _map.StripText);
            Release(_keyboard.mKey);
        }
    }
}
