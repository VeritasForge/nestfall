using System.Collections;
using System.Collections.Generic;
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
        ZoneEncounter _encounter;
        EncounterTuning _waves;
        EnemyRoster _roster;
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

            // 적이 하나도 나오지 않는 웨이브 3개: 0.2초마다 번호만 올라간다.
            _waves = ScriptableObject.CreateInstance<EncounterTuning>();
            _waves.secondsBetweenWaves = 0.2f;
            _enemy = ScriptableObject.CreateInstance<EnemyTuning>();
            _roster = ScriptableObject.CreateInstance<EnemyRoster>();
            _roster.swarmerTuning = _enemy;
            _encounter = new GameObject("Encounter").AddComponent<ZoneEncounter>();
            _encounter.transform.SetParent(_root.transform);
            _encounter.Configure(_waves, _roster, null, new Transform[0]);

            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.transform.SetParent(_root.transform);
            _loop = new GameObject("Game").AddComponent<GameLoop>();
            _loop.transform.SetParent(_root.transform);
            _loop.RestartAction = () => { };
            _loop.Begin(_player, _hud);
            _hud.SetEncounter(_encounter);
            _encounter.BeginWaves(_player.Body, _player.Weapon, null, new Colony.Core.WaveSpec[3], 1);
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
        public IEnumerator Sensitivity_change_shows_the_new_value_briefly()
        {
            yield return null;
            Assert.IsFalse(_hud.NoticeVisible);
            _player.Look.AdjustSensitivity(+1);
            yield return null;
            Assert.IsTrue(_hud.NoticeVisible);
            Assert.AreEqual("마우스 감도 0.33", _hud.NoticeText);
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(_hud.NoticeVisible);
        }

        [UnityTest]
        public IEnumerator Weapon_slots_show_owned_weapons_and_the_current_one()
        {
            yield return null;
            Assert.AreEqual("1 소총", _hud.WeaponSlotsText);
            var shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            shotgun.displayName = "산탄총";
            _player.Weapon.Give(shotgun);
            yield return null;
            Assert.AreEqual("1 소총   2 산탄총", _hud.WeaponSlotsText);
            Assert.AreEqual("산탄총", _hud.WeaponNameText);
            Object.Destroy(shotgun);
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
        public IEnumerator Wave_label_follows_the_encounter()
        {
            yield return null;
            Assert.AreEqual("웨이브 1 / 3", _hud.WaveText);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("웨이브 2 / 3", _hud.WaveText);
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

        // 플레이어 4m 앞, 눈높이에 체력 30의 표적을 둔다. 소총(25)으로 두 발째에 죽는다.
        Damageable MakeTargetInFront()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(_root.transform);
            cube.transform.position = new Vector3(0f, 1.7f, 4f);
            Physics.SyncTransforms();
            var target = cube.AddComponent<Damageable>();
            target.Init(30);
            // 조작이 켜져 있으면 플레이어가 매 프레임 실제 마우스 상태(누르지 않음)로 사격을 꺼 버린다.
            _player.SetControlEnabled(false);
            return target;
        }

        [UnityTest]
        public IEnumerator Hit_marker_shows_on_hit_turns_red_on_kill_and_fades()
        {
            MakeTargetInFront();
            yield return null;
            Assert.IsFalse(_hud.HitMarkerVisible);
            var seen = new List<string>();
            _player.Weapon.HitTarget += (target, killed) =>
                seen.Add(_hud.HitMarkerVisible + "/" + _hud.HitMarkerIsKill);
            _player.Weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.35f);
            _player.Weapon.SetFireHeld(false);
            Assert.AreEqual(new[] { "True/False", "True/True" }, seen.ToArray());
            yield return new WaitForSeconds(0.3f);            // hitMarkerSeconds 0.12
            Assert.IsFalse(_hud.HitMarkerVisible);
        }

        [UnityTest]
        public IEnumerator Damage_flashes_the_screen_edges_red_then_fades()
        {
            yield return null;
            Assert.AreEqual(0f, _hud.DamageVignetteAlpha);
            _player.Body.ApplyDamage(10);
            Assert.AreEqual(0.45f, _hud.DamageVignetteAlpha, 0.001f);   // damageVignetteAlpha
            yield return new WaitForSeconds(0.5f);            // damageVignetteSeconds 0.4
            Assert.AreEqual(0f, _hud.DamageVignetteAlpha);
        }

        [UnityTest]
        public IEnumerator Zero_feel_values_turn_the_hud_effects_off()
        {
            _player.Feel.hitMarkerSeconds = 0f;
            _player.Feel.damageVignetteAlpha = 0f;
            MakeTargetInFront();
            yield return null;
            _player.Weapon.SetFireHeld(true);
            yield return new WaitForSeconds(0.15f);
            _player.Weapon.SetFireHeld(false);
            Assert.IsFalse(_hud.HitMarkerVisible);
            _player.Body.ApplyDamage(10);
            Assert.AreEqual(0f, _hud.DamageVignetteAlpha);
        }

        [UnityTest]
        public IEnumerator Zone_display_shows_the_depth_and_cleared_pips()
        {
            yield return null;
            Assert.IsFalse(_hud.ZoneVisible);                 // 판이 없으면 구역 표시도 없다
            _hud.SetZone(3, 9, 2);
            yield return null;
            Assert.IsTrue(_hud.ZoneVisible);
            Assert.AreEqual("구역 3 / 9", _hud.ZoneText);
            Assert.AreEqual(9, _hud.ZonePipCount);
            Assert.AreEqual(2, _hud.ZonePipsLit);
        }

        [UnityTest]
        public IEnumerator Notice_shows_text_briefly()
        {
            yield return null;
            _hud.ShowNotice("산탄총 획득");
            yield return null;
            Assert.IsTrue(_hud.NoticeVisible);
            Assert.AreEqual("산탄총 획득", _hud.NoticeText);
            yield return new WaitForSeconds(1.7f);
            Assert.IsFalse(_hud.NoticeVisible);
        }

        [UnityTest]
        public IEnumerator Samples_plate_shows_the_count()
        {
            yield return null;
            Assert.IsFalse(_hud.SamplesVisible);                  // 판이 알려 주기 전에는 숨김
            _hud.SetSamples(37);
            Assert.IsTrue(_hud.SamplesVisible);
            Assert.AreEqual("샘플 37", _hud.SamplesText);
        }

        [UnityTest]
        public IEnumerator Boss_bar_follows_health()
        {
            yield return null;
            _hud.SetZone(3, 9, 2);
            Assert.IsFalse(_hud.BossVisible);
            var health = new Colony.Core.Health(200);
            _hud.ShowBoss("둥지 여왕", health);
            Assert.IsTrue(_hud.BossVisible);
            Assert.AreEqual("둥지 여왕", _hud.BossName);
            Assert.IsFalse(_hud.ZoneVisible);                      // 구역 표시 자리에 보스 막대
            health.Damage(100);
            yield return null;
            Assert.AreEqual(0.5f, _hud.BossFill, 0.01f);
        }

        // 탄창이 1/4 이하로 남고 여분 탄이 있으면 탄약 아래에 "R 재장전"이 뜬다(재장전 키를 모르는 사람을 위해).
        [UnityTest]
        public IEnumerator Hint_shows_when_the_magazine_is_low()
        {
            yield return null;
            Assert.IsFalse(_hud.ReloadHintVisible);
            for (int i = 0; i < 18; i++) _player.Weapon.Ammo.TryConsume();   // 24발 중 6발 남음
            yield return null;
            Assert.IsTrue(_hud.ReloadHintVisible);
            Assert.AreEqual("R 재장전", _hud.ReloadHintText);
        }

        [UnityTest]
        public IEnumerator Hint_hides_while_reloading_and_when_full()
        {
            for (int i = 0; i < 18; i++) _player.Weapon.Ammo.TryConsume();
            yield return null;
            Assert.IsTrue(_hud.ReloadHintVisible);
            _player.Weapon.RequestReload();
            yield return null;
            Assert.IsFalse(_hud.ReloadHintVisible);
            float end = Time.time + 5f;
            while (_player.Weapon.IsReloading && Time.time < end) yield return null;
            yield return null;
            Assert.IsFalse(_player.Weapon.IsReloading);
            Assert.IsFalse(_hud.ReloadHintVisible);
        }

        [UnityTest]
        public IEnumerator Hint_hides_without_reserve()
        {
            var ammo = _player.Weapon.Ammo;
            while (ammo.Reserve > 0)                                         // 여분을 다 쓴다
            {
                while (ammo.TryConsume()) { }
                ammo.Reload();
            }
            for (int i = 0; i < 18 && ammo.Loaded > 1; i++) ammo.TryConsume();
            yield return null;
            Assert.IsTrue(ammo.IsLow);
            Assert.AreEqual(0, ammo.Reserve);
            Assert.IsFalse(_hud.ReloadHintVisible);
        }

        // 수류탄 수: 탄약 옆에 "수류탄 2". 0개면 흐리게.
        [UnityTest]
        public IEnumerator Grenade_count_shows_and_dims_at_zero()
        {
            yield return null;
            Assert.AreEqual("수류탄 2", _hud.GrenadeText);
            Assert.IsFalse(_hud.GrenadeDimmed);
            _player.Weapon.AddGrenades(-2);
            yield return null;
            Assert.AreEqual("수류탄 0", _hud.GrenadeText);
            Assert.IsTrue(_hud.GrenadeDimmed);
        }

        // 칼을 들면 무기 이름은 "칼", 탄약 자리는 "—", 재장전 알림은 없다. 무기 목록 끝에 "4 칼"이 있다.
        [UnityTest]
        public IEnumerator Knife_shows_its_name_and_no_ammo()
        {
            var knife = ScriptableObject.CreateInstance<WeaponTuning>();
            knife.displayName = "칼";
            knife.kind = WeaponKind.Melee;
            TestRig.SetField(_player.Weapon, "knife", knife);
            for (int i = 0; i < 20; i++) _player.Weapon.Ammo.TryConsume();   // 총의 탄이 적어도
            _player.Weapon.EquipKnife();
            yield return null;
            Assert.AreEqual("칼", _hud.WeaponNameText);
            Assert.AreEqual("—", _hud.MagazineText);
            Assert.AreEqual("", _hud.ReserveText);
            Assert.IsFalse(_hud.ReloadHintVisible);
            StringAssert.EndsWith("4 칼", _hud.WeaponSlotsText);
            _player.Weapon.Equip(0);
            yield return null;
            Assert.AreEqual("소총", _hud.WeaponNameText);
            Assert.AreEqual("4", _hud.MagazineText);
            Object.Destroy(knife);
        }
    }
}
