using System.Collections;
using System.Collections.Generic;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 효과음: 장면의 SoundBoard 하나가 사건(SoundCue)을 받아 AudioSource 풀(24)로 낸다.
    // 사건마다 알맞은 소리가 나고, 같은 소리는 한 프레임에 정해진 수(maxPerFrame)까지만 난다.
    public class SoundTests
    {
        GameObject _root;
        SoundBank _bank;
        readonly List<SoundCue> _played = new List<SoundCue>();

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _root.AddComponent<AudioListener>();
            _bank = ScriptableObject.CreateInstance<SoundBank>();
            var cues = (SoundCue[])System.Enum.GetValues(typeof(SoundCue));
            _bank.entries = new SoundEntry[cues.Length];
            for (int i = 0; i < cues.Length; i++)
                _bank.entries[i] = new SoundEntry { cue = cues[i], clips = new[] { AudioClip.Create(cues[i].ToString(), 4410, 1, 44100, false) }, maxPerFrame = 4 };
            var board = new GameObject("Sound");
            board.SetActive(false);
            board.transform.SetParent(_root.transform);
            TestRig.SetField(board.AddComponent<SoundBoard>(), "bank", _bank);
            board.SetActive(true);
            _played.Clear();
            SoundBoard.Played += _played.Add;
        }

        [TearDown]
        public void TearDown()
        {
            SoundBoard.Played -= _played.Add;
            Object.Destroy(_root);
            Object.Destroy(_bank);
        }

        int Count(SoundCue cue) => _played.FindAll(c => c == cue).Count;

        // 원점 높이 1m에서 z+를 보는 사수(무기·몸·소리 연결). 5m 앞에 벽.
        PlayerWeapon MakeShooter(out Damageable body)
        {
            var shooter = new GameObject("Shooter");
            shooter.SetActive(false);
            shooter.transform.SetParent(_root.transform);
            shooter.transform.position = new Vector3(0f, 1f, 0f);
            var camera = shooter.AddComponent<Camera>();
            var weapon = shooter.AddComponent<PlayerWeapon>();
            body = shooter.AddComponent<Damageable>();
            body.Init(100);
            shooter.AddComponent<SoundHooks>();
            shooter.SetActive(true);
            weapon.Init(ScriptableObject.CreateInstance<PlayerTuning>(), ScriptableObject.CreateInstance<WeaponTuning>(), camera);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_root.transform);
            wall.transform.position = new Vector3(0f, 1f, 5f);
            Physics.SyncTransforms();
            return weapon;
        }

        IEnumerator ShootOnce(PlayerWeapon weapon)
        {
            weapon.SetFireHeld(true);
            yield return null;
            weapon.SetFireHeld(false);
            yield return new WaitForSeconds(0.05f);
        }

        [UnityTest]
        public IEnumerator Each_event_plays_its_cue()
        {
            var weapon = MakeShooter(out Damageable body);
            yield return null;

            // 사격: 무기마다 다른 소리
            yield return ShootOnce(weapon);
            Assert.AreEqual(1, Count(SoundCue.RifleShot));
            var shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            shotgun.kind = WeaponKind.Pellets;
            shotgun.pelletCount = 8;
            weapon.Give(shotgun);
            weapon.Equip(1);
            yield return new WaitForSeconds(PlayerWeapon.SwitchSeconds + 0.05f);
            yield return ShootOnce(weapon);
            Assert.AreEqual(1, Count(SoundCue.ShotgunShot));
            var launcher = ScriptableObject.CreateInstance<WeaponTuning>();
            launcher.kind = WeaponKind.Grenade;
            weapon.Give(launcher);
            weapon.Equip(2);
            yield return new WaitForSeconds(PlayerWeapon.SwitchSeconds + 0.05f);
            yield return ShootOnce(weapon);
            Assert.AreEqual(1, Count(SoundCue.LauncherShot));

            // 플레이어 피격
            body.ApplyDamage(10);
            Assert.AreEqual(1, Count(SoundCue.PlayerHurt));

            // 문
            var door = new GameObject("Door");
            door.SetActive(false);
            door.transform.SetParent(_root.transform);
            var panel = new GameObject("Panel").transform;
            panel.SetParent(door.transform, false);
            var doorComponent = door.AddComponent<Door>();
            TestRig.SetField(doorComponent, "panel", panel);
            door.SetActive(true);
            bool? moved = null;
            doorComponent.Moved += open => moved = open;
            doorComponent.Open();
            Assert.AreEqual(true, moved);
            Assert.AreEqual(1, Count(SoundCue.DoorOpen));
            doorComponent.Open();                               // 이미 열려 있으면 소리 없음
            Assert.AreEqual(1, Count(SoundCue.DoorOpen));
            doorComponent.Close();
            Assert.AreEqual(false, moved);
            Assert.AreEqual(1, Count(SoundCue.DoorClose));

            // 보급품 화면: 열림, 고름
            var supplies = new GameObject("Supplies").AddComponent<SupplyScreen>();
            supplies.transform.SetParent(_root.transform);
            int opened = 0, chose = 0;
            supplies.Opened += () => opened++;
            supplies.Chose += () => chose++;
            supplies.Show(new[] { UpgradeCatalog.Get(UpgradeId.HighVelocityRounds), UpgradeCatalog.Get(UpgradeId.LightGear) }, card => { });
            Assert.AreEqual(1, opened);
            Assert.AreEqual(1, Count(SoundCue.SupplyOpen));
            supplies.Choose(0);
            Assert.AreEqual(1, chose);
            Assert.AreEqual(1, Count(SoundCue.CardPick));

            // 적 처치
            var enemy = new GameObject("Enemy");
            enemy.SetActive(false);
            enemy.transform.SetParent(_root.transform);
            var enemyBody = enemy.AddComponent<Damageable>();
            enemyBody.Init(30);
            enemy.AddComponent<CreatureVoice>();
            enemy.SetActive(true);
            yield return null;
            enemyBody.ApplyDamage(10);
            Assert.AreEqual(1, Count(SoundCue.EnemyHurt));
            enemyBody.ApplyDamage(30);
            Assert.AreEqual(1, Count(SoundCue.EnemyDie));

            // 줍기(무기 상자를 플레이어 자리에)
            var player = TestRig.MakePlayer(_root.transform, new Vector3(20f, 0.1f, 0f));
            player.SetControlEnabled(false);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(20f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(10f, 1f, 10f);
            var cache = WeaponCacheTests.MakeCache(_root.transform, new Vector3(20f, 0f, 0f));
            cache.Init(shotgun, player.Weapon);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, Count(SoundCue.Pickup));

            Object.Destroy(shotgun);
            Object.Destroy(launcher);
        }

        [UnityTest]
        public IEnumerator Same_cue_is_capped_per_frame()
        {
            yield return null;
            for (int i = 0; i < 20; i++) SoundBoard.Play(SoundCue.EnemyDie, new Vector3(i, 0f, 0f));
            Assert.AreEqual(4, Count(SoundCue.EnemyDie));          // maxPerFrame
            yield return null;
            SoundBoard.Play(SoundCue.EnemyDie, Vector3.zero);       // 다음 프레임에는 다시 난다
            Assert.AreEqual(5, Count(SoundCue.EnemyDie));
            for (int i = 0; i < 40; i++) SoundBoard.Play((SoundCue)(i % 10), Vector3.zero);
            Assert.LessOrEqual(_root.GetComponentsInChildren<AudioSource>().Length, SoundBoard.Voices);
        }

        [Test]
        public void Bank_changes_are_seen_right_away()
        {
            var bank = ScriptableObject.CreateInstance<SoundBank>();
            var first = new SoundEntry { cue = SoundCue.RifleShot, volume = 0.5f };
            bank.entries = new[] { first };
            Assert.AreSame(first, bank.Get(SoundCue.RifleShot));
            var second = new SoundEntry { cue = SoundCue.RifleShot, volume = 0.2f };
            bank.entries = new[] { second };                                  // 다시 조립(같은 길이의 새 배열)
            Assert.AreSame(second, bank.Get(SoundCue.RifleShot));
            Object.DestroyImmediate(bank);
        }

#if UNITY_EDITOR
        // 게임의 소리 설정: 짧아야 할 소리(대시·발소리·클릭 등)는 1초 이하, 어떤 소리도 2.5초를 넘지 않는다(목소리 24개를 오래 붙잡지 않게).
        [Test]
        public void Bank_clips_are_short()
        {
            var bank = UnityEditor.AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/Game/Audio/SoundBank.asset");
            Assert.IsNotNull(bank);
            var quick = new[] { SoundCue.Dash, SoundCue.Footstep, SoundCue.UiClick, SoundCue.DryFire, SoundCue.Reload, SoundCue.Melee, SoundCue.Pickup, SoundCue.CardPick };
            foreach (var entry in bank.entries)
                foreach (var clip in entry.clips)
                {
                    Assert.LessOrEqual(clip.length, 2.5f, $"{entry.cue}: {clip.name}");
                    if (System.Array.IndexOf(quick, entry.cue) >= 0) Assert.LessOrEqual(clip.length, 1f, $"{entry.cue}: {clip.name}");
                }
        }
#endif

        [UnityTest]
        public IEnumerator Shotgun_pellets_make_one_shot_sound()
        {
            var weapon = MakeShooter(out _);
            var shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
            shotgun.kind = WeaponKind.Pellets;
            shotgun.pelletCount = 8;
            shotgun.spreadDegrees = 3f;
            weapon.Give(shotgun);
            weapon.Equip(1);
            yield return new WaitForSeconds(PlayerWeapon.SwitchSeconds + 0.05f);
            yield return ShootOnce(weapon);
            Assert.AreEqual(1, Count(SoundCue.ShotgunShot));
            Assert.AreEqual(0, Count(SoundCue.RifleShot));
            Object.Destroy(shotgun);
        }

        [UnityTest]
        public IEnumerator Footsteps_follow_running_not_standing()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(100f, 1f, 100f);
            var walker = new GameObject("Walker");
            walker.SetActive(false);
            walker.transform.SetParent(_root.transform);
            walker.transform.position = new Vector3(0f, 0.1f, -40f);
            var controller = walker.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            var steps = walker.AddComponent<Footsteps>();
            TestRig.SetField(steps, "controller", controller);
            walker.SetActive(true);
            Physics.SyncTransforms();

            IEnumerator Move(Vector3 velocity, float seconds)
            {
                float end = Time.time + seconds;
                while (Time.time < end)
                {
                    controller.Move((velocity + Vector3.down * 2f) * Time.deltaTime);
                    yield return null;
                }
            }

            yield return Move(Vector3.zero, 0.3f);                  // 바닥에 내려앉기
            int before = Count(SoundCue.Footstep);
            yield return Move(Vector3.zero, 1f);                    // 서 있음
            Assert.AreEqual(before, Count(SoundCue.Footstep));
            yield return Move(new Vector3(0f, 0f, 6f), 1f);         // 달림: 0.38초마다 → 1초에 2~3번
            int running = Count(SoundCue.Footstep) - before;
            Assert.GreaterOrEqual(running, 2);
            Assert.LessOrEqual(running, 3);

            controller.enabled = false;
            walker.transform.position = new Vector3(0f, 50f, 0f);   // 공중
            controller.enabled = true;
            int air = Count(SoundCue.Footstep);
            float end2 = Time.time + 0.8f;
            while (Time.time < end2)
            {
                controller.Move(new Vector3(0f, 0f, 6f) * Time.deltaTime);
                yield return null;
            }
            Assert.AreEqual(air, Count(SoundCue.Footstep));
        }

        // 소리마다 들리는 거리를 따로 둘 수 있다(적이 죽는 소리는 40m까지 — 총소리에 묻히지 않게).
        [UnityTest]
        public IEnumerator Far_distance_follows_the_entry()
        {
            foreach (var entry in _bank.entries)
                if (entry.cue == SoundCue.EnemyDie) entry.maxDistance = 40f;
            yield return null;
            SoundBoard.Play(SoundCue.EnemyDie, new Vector3(0f, 0f, 5f));
            Assert.AreEqual(40f, Playing("EnemyDie").maxDistance, 0.001f);
            SoundBoard.Play(SoundCue.EnemyHurt, new Vector3(0f, 0f, 5f));
            Assert.AreEqual(30f, Playing("EnemyHurt").maxDistance, 0.001f);
        }

        AudioSource Playing(string clip)
        {
            foreach (var source in _root.GetComponentsInChildren<AudioSource>())
                if (source.isPlaying && source.clip != null && source.clip.name == clip) return source;
            Assert.Fail(clip + " 소리를 내는 곳이 없다");
            return null;
        }
    }
}
