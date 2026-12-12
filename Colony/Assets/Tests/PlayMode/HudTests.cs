using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    public class HudTests
    {
        GameObject _root;
        Player _player;
        GameLoop _loop;
        WaveSpawner _spawner;
        WaveTuning _waves;
        EnemyTuning _enemy;
        Hud _hud;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(60f, 1f, 60f);
            Physics.SyncTransforms();
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.1f, 0f));

            // 적이 하나도 나오지 않는 웨이브: 0.2초마다 번호만 올라간다.
            _waves = ScriptableObject.CreateInstance<WaveTuning>();
            _waves.firstWaveCount = 0;
            _waves.addPerWave = 0;
            _waves.secondsBetweenWaves = 0.2f;
            _enemy = ScriptableObject.CreateInstance<EnemyTuning>();
            _spawner = new GameObject("Waves").AddComponent<WaveSpawner>();
            _spawner.transform.SetParent(_root.transform);
            _spawner.Configure(_waves, _enemy, null, null, new Transform[0]);

            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.transform.SetParent(_root.transform);
            _loop = new GameObject("Game").AddComponent<GameLoop>();
            _loop.transform.SetParent(_root.transform);
            _loop.RestartAction = () => { };
            _loop.Begin(_player, _spawner, _hud);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_waves);
            Object.Destroy(_enemy);
        }

        [UnityTest]
        public IEnumerator Health_number_and_bar_follow_damage()
        {
            yield return null;
            Assert.AreEqual("100", _hud.HealthText);
            Assert.AreEqual(1f, _hud.HealthFill, 0.001f);
            _player.Body.ApplyDamage(32);
            yield return null;
            Assert.AreEqual("68", _hud.HealthText);
            Assert.AreEqual(0.68f, _hud.HealthFill, 0.001f);
        }

        [UnityTest]
        public IEnumerator Magazine_and_reserve_follow_the_weapon()
        {
            yield return null;
            Assert.AreEqual("소총", _hud.WeaponNameText);
            Assert.AreEqual("24", _hud.MagazineText);
            Assert.AreEqual("/ 96", _hud.ReserveText);
            _player.Weapon.Ammo.TryConsume();
            yield return null;
            Assert.AreEqual("23", _hud.MagazineText);
        }

        [UnityTest]
        public IEnumerator Reserve_line_says_reloading_while_reloading()
        {
            while (_player.Weapon.Ammo.TryConsume()) { }
            _player.Weapon.RequestReload();
            yield return null;
            Assert.IsTrue(_player.Weapon.IsReloading);
            Assert.AreEqual("재장전 중", _hud.ReserveText);
        }

        [UnityTest]
        public IEnumerator Dash_pips_follow_available_charges()
        {
            yield return null;
            Assert.AreEqual(2, _hud.DashPipCount);
            Assert.AreEqual(2, _hud.DashPipsLit);
            _player.transform.Rotate(0f, 180f, 0f);
            Assert.IsTrue(_player.Motor.RequestDash());
            yield return null;
            Assert.AreEqual(1, _hud.DashPipsLit);
        }

        [UnityTest]
        public IEnumerator Wave_label_follows_the_spawner()
        {
            yield return null;
            Assert.AreEqual("웨이브 1", _hud.WaveText);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("웨이브 2", _hud.WaveText);
        }

        [UnityTest]
        public IEnumerator Death_message_shows_only_after_death()
        {
            yield return null;
            Assert.IsFalse(_hud.DeathMessageVisible);
            Assert.IsTrue(_hud.AimVisible);
            _player.Body.ApplyDamage(1000);
            yield return null;
            Assert.IsTrue(_hud.DeathMessageVisible);
            Assert.AreEqual("전사 — 다음 대원 투입 준비 중", _hud.DeathMessageText);
            Assert.IsFalse(_hud.AimVisible);   // 조준점과 대시 막대가 안내 문구와 겹치지 않게 숨긴다
        }
    }
}
