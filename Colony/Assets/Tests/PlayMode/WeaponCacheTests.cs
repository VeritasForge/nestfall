using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 쓰러진 대원 자리의 무기 상자: 닿으면 무기를 한 번 주고 사라진다. 레이더에는 노란 점으로 보인다.
    public class WeaponCacheTests
    {
        GameObject _root;
        Player _player;
        Hud _hud;
        WeaponTuning _shotgun;
        WeaponCache _cache;
        int _taken;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            Physics.SyncTransforms();
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));
            _player.SetControlEnabled(false);
            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.transform.SetParent(_root.transform);
            var loop = new GameObject("Game").AddComponent<GameLoop>();
            loop.transform.SetParent(_root.transform);
            loop.RestartAction = () => { };
            loop.Begin(_player, _hud);

            _shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            _shotgun.displayName = "산탄총";
            _cache = MakeCache(_root.transform, new Vector3(0f, 0f, 10f));
            _cache.Init(_shotgun, _player.Weapon);
            _taken = 0;
            _cache.Taken += weapon => _taken++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_shotgun);
        }

        // 프리팹과 같은 짜임: 감지 상자(2m), 움직이지 않는 물리 몸체, 무기 상자.
        public static WeaponCache MakeCache(Transform parent, Vector3 position)
        {
            var cache = new GameObject("Weapon Cache");
            cache.transform.SetParent(parent);
            cache.transform.position = position;
            var box = cache.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2f, 2f, 2f);
            box.center = new Vector3(0f, 1f, 0f);
            cache.AddComponent<Rigidbody>().isKinematic = true;
            return cache.AddComponent<WeaponCache>();
        }

        void MovePlayer(Vector3 position)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = position;
            controller.enabled = true;
        }

        [UnityTest]
        public IEnumerator Touching_the_cache_gives_the_weapon_once()
        {
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(1, _player.Weapon.Slots.Count);           // 멀리 있으면 줍지 않는다
            MovePlayer(new Vector3(0f, 0.1f, 10f));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(2, _player.Weapon.Slots.Count);
            Assert.AreSame(_shotgun, _player.Weapon.Current.Tuning);  // 처음 얻은 무기로 바로 바뀐다
            Assert.AreEqual(1, _taken);
            Assert.IsTrue(_cache == null);                            // 주우면 사라진다
        }

        [UnityTest]
        public IEnumerator Radar_shows_the_cache_as_a_marker()
        {
            _hud.SetMarkers(new[] { _cache.transform });
            yield return null;
            Assert.AreEqual(1, _hud.RadarMarkerCount);
            Assert.AreEqual(0f, _hud.RadarMarker(0).x, 0.01f);        // 바로 앞 10m = 레이더 반경(20m)의 절반 위쪽
            Assert.AreEqual(0.5f, _hud.RadarMarker(0).y, 0.01f);
            Assert.AreEqual(0, _hud.RadarDotCount);                   // 적 점과는 따로 센다
            Object.Destroy(_cache.gameObject);
            yield return null;
            Assert.AreEqual(0, _hud.RadarMarkerCount);                 // 사라진 상자는 지운다
        }
    }
}
