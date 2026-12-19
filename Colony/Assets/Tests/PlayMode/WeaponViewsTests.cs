using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 손에 든 총 모델: 지금 든 무기의 모델만 보이고, 총구 불꽃(MuzzleFlash)은 그 모델의 총구(Muzzle)에 붙는다.
    // 빨리 바꿔도(한 프레임에 여러 번) 마지막 무기의 모델이 남고, 무장을 풀면(수송선) 아무것도 안 보인다.
    public class WeaponViewsTests
    {
        GameObject _root;
        Player _player;
        WeaponViews _views;
        WeaponTuning[] _weapons;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, Vector3.zero, withMuzzle: true, withViews: true);
            _player.SetControlEnabled(false);
            _views = _player.GetComponentInChildren<WeaponViews>(true);
            _weapons = new WeaponTuning[3];
            var rifle = (WeaponTuning)typeof(Player).GetField("weaponTuning",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_player);
            _weapons[0] = rifle;
            for (int i = 1; i < 3; i++) _weapons[i] = ScriptableObject.CreateInstance<WeaponTuning>();
            for (int i = 0; i < 3; i++) _weapons[i].viewModel = MakeView("View" + i, 0.3f + i * 0.1f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            for (int i = 1; i < 3; i++) Object.Destroy(_weapons[i]);
        }

        // 모델 본: 몸통과 총구 자리(Muzzle). 장면에 꺼 둔 오브젝트를 본으로 쓴다(프리팹처럼 복제된다).
        GameObject MakeView(string name, float muzzleZ)
        {
            var view = new GameObject(name);
            view.SetActive(false);
            view.transform.SetParent(_root.transform);
            GameObject.CreatePrimitive(PrimitiveType.Cube).transform.SetParent(view.transform, false);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(view.transform, false);
            muzzle.localPosition = new Vector3(0f, 0f, muzzleZ);
            return view;
        }

        static bool IsCopyOf(GameObject instance, string name) => instance != null && instance.name.StartsWith(name);

        [UnityTest]
        public IEnumerator View_model_follows_quick_switches()
        {
            _player.SetArmed(true);
            yield return null;
            Assert.IsTrue(IsCopyOf(_views.Current, "View0"), "처음에는 소총");
            _player.Weapon.Give(_weapons[1]);
            _player.Weapon.Give(_weapons[2]);
            yield return null;
            Assert.IsTrue(IsCopyOf(_views.Current, "View2"), "새로 받은 무기를 바로 든다(Give)");

            _player.Weapon.Equip(1);
            yield return null;
            _player.Weapon.Equip(2);
            yield return null;
            _player.Weapon.Equip(0);
            yield return null;
            Assert.IsTrue(IsCopyOf(_views.Current, "View0"));

            _player.Weapon.Equip(1);                      // 한 프레임에 여러 번
            _player.Weapon.Equip(2);
            yield return null;
            Assert.IsTrue(IsCopyOf(_views.Current, "View2"));
            int shown = 0;
            foreach (Transform child in _views.transform)
                if (child.gameObject.activeSelf && child.name.StartsWith("View")) shown++;
            Assert.AreEqual(1, shown, "보이는 모델은 하나");
            var flash = _player.GetComponentInChildren<MuzzleFlash>(true);
            Assert.AreSame(_views.Muzzle, flash.transform.parent, "총구 불꽃은 지금 총의 총구에");
            Assert.AreEqual(0.5f, _views.Muzzle.localPosition.z, 0.001f);
        }

        [UnityTest]
        public IEnumerator Unarmed_hides_every_view_model()
        {
            _player.SetArmed(true);
            yield return null;
            Assert.IsTrue(_views.Current.activeInHierarchy);
            _player.SetArmed(false);
            yield return null;
            Assert.IsFalse(_views.Current.activeInHierarchy);
            _player.SetArmed(true);
            yield return null;
            Assert.IsTrue(_views.Current.activeInHierarchy);
        }

        // 칼을 휘두르는 중에 총으로 바꾸면 총은 비틀리지 않고 제자세로 나온다(최종 검토에서 찾음).
        [UnityTest]
        public IEnumerator Switching_away_mid_swing_keeps_the_gun_straight()
        {
            var knife = ScriptableObject.CreateInstance<WeaponTuning>();
            knife.kind = WeaponKind.Melee;
            knife.shotsPerSecond = 1f / 0.35f;
            knife.range = 2.4f;
            knife.viewModel = MakeView("KnifeView", 0.2f);
            TestRig.SetField(_player.Weapon, "knife", knife);
            _player.SetArmed(true);
            yield return null;
            var rifleRest = _views.Current.transform.localRotation;
            _player.Weapon.EquipKnife();
            yield return new WaitForSeconds(0.3f);
            _player.Weapon.SetFireHeld(true);                     // 한 번 벤다
            yield return null;
            _player.Weapon.SetFireHeld(false);
            Assert.IsTrue(_views.Swinging);
            _player.Weapon.Equip(0);                              // 휘두르는 중에 소총으로
            yield return null;
            yield return null;
            Assert.IsTrue(IsCopyOf(_views.Current, "View0"));
            Assert.AreEqual(0f, Quaternion.Angle(rifleRest, _views.Current.transform.localRotation), 0.5f);
            Assert.IsFalse(_views.Swinging);
            Object.Destroy(knife);
        }

        // 총을 들고 근접 공격(F)을 하면 총 모델이 제자리에서 벗어나 휘둘렀다가(자리와 방향이 함께) 제자리로 돌아온다.
        [UnityTest]
        public IEnumerator Melee_swings_the_held_gun_and_returns()
        {
            _player.SetArmed(true);
            yield return null;
            var view = _views.Current.transform;
            var restPosition = view.localPosition;
            var restRotation = view.localRotation;
            _player.Weapon.RequestMelee();
            float farthest = 0f, mostTurned = 0f;
            float until = Time.time + 0.6f;
            while (Time.time < until)
            {
                farthest = Mathf.Max(farthest, Vector3.Distance(restPosition, view.localPosition));
                mostTurned = Mathf.Max(mostTurned, Quaternion.Angle(restRotation, view.localRotation));
                yield return null;
            }
            Assert.Greater(farthest, 0.1f, "총이 앞으로 나간다");
            Assert.Greater(mostTurned, 30f, "총이 돈다");
            Assert.IsFalse(_views.Swinging);
            Assert.AreEqual(0f, Vector3.Distance(restPosition, view.localPosition), 0.001f, "끝나면 제자리");
            Assert.AreEqual(0f, Quaternion.Angle(restRotation, view.localRotation), 0.5f);
        }

        // 휘두르는 길(SwingPath)이 있는 모델(칼을 쥔 팔)은 휘두르는 동안 그 길을 따라 자리와 방향이 함께 움직이고, 끝나면 제자리로 돌아온다.
        [UnityTest]
        public IEnumerator Swing_follows_the_views_path_and_returns()
        {
            var knife = ScriptableObject.CreateInstance<WeaponTuning>();
            knife.kind = WeaponKind.Melee;
            knife.shotsPerSecond = 1f / 0.35f;
            knife.range = 2.4f;
            knife.viewModel = MakeView("KnifeView", 0.2f);
            var rest = new Vector3(0.4f, -0.3f, 0.2f);
            knife.viewModel.transform.localPosition = rest;
            var far = rest + new Vector3(-0.5f, 0.1f, 0.2f);
            var turned = Quaternion.Euler(0f, -60f, 30f);
            knife.viewModel.AddComponent<SwingPath>().Set(0.3f,
                new[] { rest, far, rest }, new[] { Quaternion.identity, turned, Quaternion.identity });
            TestRig.SetField(_player.Weapon, "knife", knife);
            _player.SetArmed(true);
            _player.Weapon.EquipKnife();
            yield return new WaitForSeconds(0.3f);
            var view = _views.Current.transform;
            Assert.AreEqual(0f, Vector3.Distance(rest, view.localPosition), 0.001f);

            _player.Weapon.SetFireHeld(true);                     // 한 번 벤다
            yield return null;
            _player.Weapon.SetFireHeld(false);
            float farthest = 0f, mostTurned = 0f;
            float until = Time.time + 0.5f;
            while (Time.time < until)
            {
                farthest = Mathf.Max(farthest, Vector3.Distance(rest, view.localPosition));
                mostTurned = Mathf.Max(mostTurned, Quaternion.Angle(Quaternion.identity, view.localRotation));
                yield return null;
            }
            Assert.Greater(farthest, 0.3f, "길의 가운데(0.55m 떨어진 곳) 가까이까지 간다");
            Assert.Greater(mostTurned, 40f);
            Assert.IsFalse(_views.Swinging);
            Assert.AreEqual(0f, Vector3.Distance(rest, view.localPosition), 0.001f, "끝나면 제자리");
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, view.localRotation), 0.5f);
            Object.Destroy(knife);
        }

        [Test]
        public void Swing_path_blends_between_its_samples()
        {
            var path = new GameObject("Path").AddComponent<SwingPath>();
            path.transform.SetParent(_root.transform);
            Assert.IsFalse(path.Ready, "채우기 전에는 쓸 수 없다");
            path.Set(0.3f, new[] { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(2f, 4f, 0f) },
                new[] { Quaternion.identity, Quaternion.Euler(0f, 90f, 0f), Quaternion.Euler(0f, 90f, 0f) });
            Assert.IsTrue(path.Ready);
            Assert.AreEqual(0.3f, path.Seconds, 0.0001f);
            path.Sample(0f, out Vector3 position, out Quaternion rotation);
            Assert.AreEqual(Vector3.zero, position);
            path.Sample(0.25f, out position, out rotation);                // 첫 칸의 한가운데
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(1f, 0f, 0f), position), 0.0001f);
            Assert.AreEqual(45f, Quaternion.Angle(Quaternion.identity, rotation), 0.01f);
            path.Sample(0.75f, out position, out rotation);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(2f, 2f, 0f), position), 0.0001f);
            path.Sample(5f, out position, out rotation);                   // 범위를 넘으면 끝
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(2f, 4f, 0f), position), 0.0001f);
        }
    }
}
