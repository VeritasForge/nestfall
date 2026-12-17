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
    }
}
