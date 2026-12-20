using System.Collections;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 수송선: 단말기를 2m 안에서 바라보면 안내가 뜨고 E로 쓴다. 강하정은 판을 시작한다.
    // 처음 켜면 출동 안내, 판에서 돌아오면 깨어남 글(대원 N호, 지난 판 결과)이 뜬다. 수송선에서는 총을 쓰지 않는다.
    // 단말기 앞: 북쪽(강하정) z 3.5~4.5, 서쪽(기록) x -3.5, 동쪽(장비) x 3.5. 플레이어는 (0, 0, 2)에서 북쪽을 본다.
    public class ShipTests : InputTestFixture
    {
        Keyboard _keyboard;
        GameObject _root;
        Player _player;
        ShipDirector _ship;
        MessageScreen _message;
        ArmoryScreen _armory;
        RecordsScreen _records;
        ShipHud _hud;
        TitleScreen _title;
        SettingsScreen _settings;
        int _launches;
        int _quits;
        int _reloads;
        const string SettingsPrefix = "Test.Ship.";

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _root = new GameObject("TestRoot");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            _player = TestRig.MakePlayer(_root.transform, new Vector3(0f, 0.05f, 2f));
            var gun = new GameObject("Gun");
            gun.transform.SetParent(_player.GetComponentInChildren<Camera>().transform, false);
            TestRig.SetField(_player, "gunView", gun);
            var interactor = _player.gameObject.AddComponent<Interactor>();

            _hud = new GameObject("ShipHud").AddComponent<ShipHud>();
            _hud.transform.SetParent(_root.transform);
            _message = new GameObject("Message").AddComponent<MessageScreen>();
            _message.transform.SetParent(_root.transform);
            _armory = new GameObject("Armory").AddComponent<ArmoryScreen>();
            _armory.transform.SetParent(_root.transform);
            _records = new GameObject("Records").AddComponent<RecordsScreen>();
            _records.transform.SetParent(_root.transform);

            _title = new GameObject("Title").AddComponent<TitleScreen>();
            _title.transform.SetParent(_root.transform);
            _settings = new GameObject("Settings").AddComponent<SettingsScreen>();
            _settings.transform.SetParent(_root.transform);
            TitleScreen.ResetOnPlay();
            var holder = new GameObject("Ship");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            _ship = holder.AddComponent<ShipDirector>();
            TestRig.SetField(_ship, "player", _player);
            TestRig.SetField(_ship, "interactor", interactor);
            TestRig.SetField(_ship, "recordsTerminal", MakeTerminal("Records", new Vector3(-4f, 1f, 2f), "기록 읽기"));
            TestRig.SetField(_ship, "armoryTerminal", MakeTerminal("Armory", new Vector3(4f, 1f, 2f), "장비 해금"));
            TestRig.SetField(_ship, "podTerminal", MakeTerminal("Pod", new Vector3(0f, 1f, 4f), "강하"));
            TestRig.SetField(_ship, "hud", _hud);
            TestRig.SetField(_ship, "message", _message);
            TestRig.SetField(_ship, "armory", _armory);
            TestRig.SetField(_ship, "records", _records);
            TestRig.SetField(_ship, "title", _title);
            TestRig.SetField(_ship, "settings", _settings);
            TestRig.SetField(_ship, "autoStart", false);
            holder.SetActive(true);
            _launches = 0;
            _ship.LaunchAction = () => _launches++;
            _quits = 0;
            _reloads = 0;
            _ship.QuitAction = () => _quits++;
            _ship.ReloadAction = () => _reloads++;
            _ship.Settings = new GameSettings(SettingsPrefix);
            Physics.SyncTransforms();
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            RunHandoff.LastResult = null;
            TitleScreen.ResetOnPlay();
            new GameSettings(SettingsPrefix).DeleteAll();
            base.TearDown();
        }

        Terminal MakeTerminal(string name, Vector3 position, string prompt)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(_root.transform);
            box.transform.position = position;
            box.transform.localScale = new Vector3(1f, 2f, 1f);
            var terminal = box.AddComponent<Terminal>();
            TestRig.SetField(terminal, "prompt", prompt);
            return terminal;
        }

        void Place(Vector3 position, float yaw)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        // 지난 판 없이 출동한 적이 있는 진행으로 시작하고 첫 안내를 닫는다.
        IEnumerator BeginAndDismiss()
        {
            _ship.Begin(Progress.FromData(new ProgressData { sorties = 2, samples = 30 }), null);
            yield return null;
            _message.Close();
            yield return null;
            yield return null;
        }

        IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Looking_at_a_terminal_shows_its_prompt()
        {
            yield return BeginAndDismiss();
            Place(new Vector3(0f, 0.05f, 2f), 0f);                  // 강하정 앞면(z 3.5)까지 1.5m
            yield return null;
            Assert.IsTrue(_hud.PromptVisible);
            Assert.AreEqual("E  강하", _hud.PromptText);
            Place(new Vector3(0f, 0.05f, 2f), 180f);                // 등을 돌림
            yield return null;
            Assert.IsFalse(_hud.PromptVisible);
            Place(new Vector3(0f, 0.05f, 0.4f), 0f);                // 3m 밖
            yield return null;
            Assert.IsFalse(_hud.PromptVisible);
            Place(new Vector3(-2f, 0.05f, 2f), -90f);               // 기록 단말기 앞면(x -3.5)까지 1.5m
            yield return null;
            Assert.AreEqual("E  기록 읽기", _hud.PromptText);
        }

        [UnityTest]
        public IEnumerator E_on_the_pod_launches_the_run()
        {
            yield return BeginAndDismiss();
            Place(new Vector3(0f, 0.05f, 2f), 0f);
            yield return null;
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(1, _launches);
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(1, _launches);                           // 한 번만
        }

        [UnityTest]
        public IEnumerator Ship_plays_the_ship_track()
        {
            MusicTests.MakeMusic();
            try
            {
                _ship.Begin(new Progress(), null);
                yield return null;
                Assert.AreEqual(MusicTrack.Ship, MusicPlayer.Current);
            }
            finally
            {
                MusicTests.ClearMusic();
            }
        }

        [UnityTest]
        public IEnumerator First_launch_shows_the_briefing()
        {
            _ship.Begin(new Progress(), null);
            yield return null;
            Assert.IsTrue(_message.IsOpen);
            Assert.AreEqual(Story.BriefingTitle, _message.TitleText);
            Assert.AreEqual(Story.Briefing, _message.BodyText);
            Assert.IsFalse(_player.ControlEnabled);                  // 글을 읽는 동안은 움직이지 않는다
        }

        [UnityTest]
        public IEnumerator Waking_shows_the_last_run()
        {
            var progress = Progress.FromData(new ProgressData { sorties = 3, samples = 120 });
            _ship.Begin(progress, new RunResult { Depth = 4, Samples = 86, Records = new[] { 5 } });
            yield return null;
            Assert.IsTrue(_message.IsOpen);
            Assert.AreEqual("대원 4호 투입 준비", _message.TitleText);
            StringAssert.Contains("구역 4에서 전사", _message.BodyText);
            StringAssert.Contains("+86", _message.BodyText);
            StringAssert.Contains("가진 샘플 120", _message.BodyText);
            StringAssert.Contains("기록 1개", _message.BodyText);
            Assert.AreEqual("샘플 120", _hud.SamplesText);
        }

        [UnityTest]
        public IEnumerator Waking_without_a_last_run_just_stands_by()
        {
            _ship.Begin(Progress.FromData(new ProgressData { sorties = 2 }), null);
            yield return null;
            Assert.AreEqual("대원 3호 투입 준비", _message.TitleText);
            Assert.AreEqual("출동 대기", _message.BodyText);
        }

        [UnityTest]
        public IEnumerator E_closes_the_screen_without_reopening_it()
        {
            yield return BeginAndDismiss();
            Place(new Vector3(-2f, 0.05f, 2f), -90f);
            yield return null;
            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_records.IsOpen);                          // 기록 단말기가 기록 화면을 연다
            Assert.IsTrue(_ship.ScreenOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tap(_keyboard.eKey);
            Assert.IsFalse(_records.IsOpen);                         // E로 닫힘
            yield return null;
            yield return null;
            Assert.IsFalse(_records.IsOpen);                         // 같은 E로 다시 열리지 않는다
            Assert.IsTrue(_player.ControlEnabled);

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(_records.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_records.IsOpen);                         // Esc로도 닫힘
        }

        [UnityTest]
        public IEnumerator Ship_player_is_unarmed()
        {
            yield return BeginAndDismiss();
            var gun = _player.GetComponentInChildren<Camera>().transform.Find("Gun").gameObject;
            Assert.IsFalse(_player.Armed);
            Assert.IsFalse(gun.activeSelf);
            _player.Weapon.Give(ScriptableObject.CreateInstance<WeaponTuning>());
            _player.Weapon.Equip(0);
            yield return Tap(_keyboard.digit2Key);
            Assert.AreEqual(0, _player.Weapon.CurrentIndex);         // 무기 키도 듣지 않는다
            _player.SetArmed(true);
            Assert.IsTrue(gun.activeSelf);
            yield return Tap(_keyboard.digit2Key);
            Assert.AreEqual(1, _player.Weapon.CurrentIndex);
        }

        // 수송선에 서 있는 동안 다른 쪽(에디터의 ▶ ↔ 만든 앱)에서 판이 끝나 저장했으면, 여기서 장비를 사도 그 판의 결과를 지우지 않는다(2026-12-20).
        [UnityTest]
        public IEnumerator Unlocking_keeps_the_runs_finished_elsewhere_meanwhile()
        {
            string folder = System.IO.Path.Combine(Application.temporaryCachePath, "ship-merge-" + System.Guid.NewGuid().ToString("N"));
            string path = System.IO.Path.Combine(folder, SaveStore.FileName);
            try
            {
                var store = new SaveStore(path);
                store.Save(Progress.FromData(new ProgressData { samples = 200, sorties = 2 }));
                _ship.Store = store;
                _ship.Begin(store.Load(), null);
                yield return null;
                _message.Close();
                yield return null;
                yield return null;
                var elsewhere = new SaveStore(path);
                var theirs = elsewhere.Load();
                theirs.RecordRun(new RunResult { Samples = 40 });
                elsewhere.SaveChanges(theirs);

                Place(new Vector3(2f, 0.05f, 2f), 90f);                // 장비 단말기 앞면(x 3.5)까지 1.5m
                yield return null;
                yield return Tap(_keyboard.eKey);
                Assert.IsTrue(_armory.IsOpen);
                _armory.Click(0);                                      // 강화 방탄복(샘플 50)
                var saved = new SaveStore(path).Load();
                Assert.AreEqual(1, saved.Level(UnlockId.ArmoredVest));
                Assert.AreEqual(3, saved.Sorties, "다른 쪽에서 끝난 판이 남는다");
                Assert.AreEqual(190, saved.Samples);                   // 200 + 40 - 50
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Unlocking_saves_right_away()
        {
            string folder = System.IO.Path.Combine(Application.temporaryCachePath, "ship-save-" + System.Guid.NewGuid().ToString("N"));
            string path = System.IO.Path.Combine(folder, SaveStore.FileName);
            try
            {
                _ship.Store = new SaveStore(path);
                yield return BeginAndDismiss();                        // 샘플 30
                _ship.Progress.RecordRun(new RunResult { Samples = 170 });   // 샘플 200
                Place(new Vector3(2f, 0.05f, 2f), 90f);                // 장비 단말기 앞면(x 3.5)까지 1.5m
                yield return null;
                yield return Tap(_keyboard.eKey);
                Assert.IsTrue(_armory.IsOpen);
                Assert.IsTrue(_ship.ScreenOpen);
                _armory.Click(0);
                Assert.AreEqual(1, new SaveStore(path).Load().Level(UnlockId.ArmoredVest));
                Assert.AreEqual("샘플 150", _hud.SamplesText);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Tap(_keyboard.escapeKey);
                Assert.IsFalse(_armory.IsOpen);
                yield return null;
                yield return null;
                Assert.IsTrue(_player.ControlEnabled);
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        // 판을 포기하고(멈춤 메뉴, 판 도중에 끔) 돌아오면 깨어남 글이 "철수"다.
        [UnityTest]
        public IEnumerator Retreat_wake_text()
        {
            _ship.Begin(Progress.FromData(new ProgressData { sorties = 2 }), new RunResult { Abandoned = true, Depth = 3 });
            yield return null;
            Assert.AreEqual("구역 3에서 철수", _message.BodyText.Split('\n')[0]);
        }

        [UnityTest]
        public IEnumerator Retreat_at_the_nest_core_wake_text()
        {
            _ship.Begin(Progress.FromData(new ProgressData { sorties = 2 }), new RunResult { Abandoned = true, Depth = 10, AtNestCore = true });
            yield return null;
            Assert.AreEqual("둥지 중심에서 철수", _message.BodyText.Split('\n')[0]);
        }

        // 앱을 켜면 시작 화면이 먼저 뜨고, 진행은 "시작"을 누를 때 읽는다(확인 스크립트가 그 전에 저장 위치를 바꿀 수 있게).
        [UnityTest]
        public IEnumerator Title_comes_first_and_progress_loads_on_start()
        {
            int loads = 0;
            _ship.Open(() => { loads++; return new Progress(); }, null);
            yield return null;
            Assert.IsTrue(_title.IsOpen);
            Assert.IsTrue(_ship.TitleOpen);
            Assert.AreEqual(0, loads);
            Assert.IsFalse(_player.ControlEnabled);
            _title.Choose(TitleScreen.Choice.Start);
            yield return null;
            Assert.AreEqual(1, loads);
            Assert.IsFalse(_ship.TitleOpen);
            Assert.AreEqual(Story.BriefingTitle, _message.TitleText);
        }

        [UnityTest]
        public IEnumerator Title_shows_once_per_launch()
        {
            _ship.Open(() => new Progress(), null);
            yield return null;
            _title.Choose(TitleScreen.Choice.Start);
            yield return null;
            Assert.IsTrue(TitleScreen.ShownThisLaunch);
            Assert.IsTrue(_message.IsOpen);
            _message.Close();
            yield return null;
            _message.Close();
            yield return null;
            Object.Destroy(_ship.gameObject);
            yield return null;
            var holder = new GameObject("Ship Again");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            var again = holder.AddComponent<ShipDirector>();
            foreach (var field in new[] { "player", "interactor", "recordsTerminal", "armoryTerminal", "podTerminal", "hud", "message", "armory", "records", "title", "settings" })
                TestRig.SetField(again, field, TestRig.GetField(_ship, field));
            TestRig.SetField(again, "autoStart", false);
            holder.SetActive(true);
            again.Open(() => new Progress(), null);
            yield return null;
            Assert.IsFalse(_title.IsOpen);
            Assert.IsTrue(_message.IsOpen);
        }

        [UnityTest]
        public IEnumerator First_launch_shows_controls_after_briefing()
        {
            _ship.Begin(new Progress(), null);
            yield return null;
            Assert.AreEqual(Story.BriefingTitle, _message.TitleText);
            _message.Close();
            yield return null;
            Assert.IsTrue(_message.IsOpen);
            Assert.AreEqual(ControlsText.Title, _message.TitleText);
            Assert.AreEqual(ControlsText.Body, _message.BodyText);
            Assert.IsTrue(_ship.ScreenOpen);
            _message.Close();
            yield return null;
            Assert.IsFalse(_ship.ScreenOpen);
        }

        [UnityTest]
        public IEnumerator Returning_player_skips_controls()
        {
            _ship.Begin(Progress.FromData(new ProgressData { sorties = 1 }), null);
            yield return null;
            _message.Close();
            yield return null;
            Assert.IsFalse(_message.IsOpen);
            Assert.IsFalse(_ship.ScreenOpen);
        }

        [UnityTest]
        public IEnumerator Title_settings_return_to_title()
        {
            _ship.Open(() => new Progress(), null);
            yield return null;
            _title.Choose(TitleScreen.Choice.Settings);
            yield return null;
            Assert.IsTrue(_settings.IsOpen);
            Assert.IsFalse(_title.IsOpen);
            Assert.IsTrue(_settings.StartOverVisible);
            _settings.Close();
            yield return null;
            Assert.IsTrue(_title.IsOpen);
        }

        [UnityTest]
        public IEnumerator Title_quit_calls_quit()
        {
            _ship.Open(() => new Progress(), null);
            yield return null;
            _title.Choose(TitleScreen.Choice.Quit);
            Assert.AreEqual(1, _quits);
        }

        // 처음부터 다시: 지금 진행을 백업 파일로 복사해 두고, 새 진행(출동 0)을 저장하고, 판 기록에 한 줄을 남긴 뒤 수송선을 다시 연다.
        [Test]
        public void Start_over_backs_up_and_resets()
        {
            string folder = System.IO.Path.Combine(Application.temporaryCachePath, "start-over-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var store = new SaveStore(System.IO.Path.Combine(folder, SaveStore.FileName));
                store.Save(Progress.FromData(new ProgressData { samples = 169, sorties = 12 }));
                _ship.Store = store;
                _ship.StartOver();
                var backups = System.IO.Directory.GetFiles(folder, "progress.backup-*.json");
                Assert.AreEqual(1, backups.Length);
                StringAssert.Contains("\"samples\": 169", System.IO.File.ReadAllText(backups[0]));
                var fresh = new SaveStore(store.Path).Load();
                Assert.AreEqual(0, fresh.Samples);
                Assert.AreEqual(0, fresh.Sorties);
                Assert.AreEqual(1, _reloads);
                var log = System.IO.File.ReadAllLines(System.IO.Path.Combine(folder, RunLog.FileName));
                StringAssert.EndsWith("\t새로 시작", log[log.Length - 1]);
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        PauseMenu MakeShipPause() => PauseMenuTests.MakePause(_root.transform, _player, _settings, _message, null, _ship);

        // 출동 안내를 닫은 그 Esc가 멈춤 메뉴를 열지 않는다.
        [UnityTest]
        public IEnumerator Esc_that_closes_a_ship_screen_does_not_open_the_pause_menu()
        {
            var pause = MakeShipPause();
            _ship.Begin(Progress.FromData(new ProgressData { sorties = 2 }), null);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(_message.IsOpen);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_message.IsOpen);
            Assert.IsFalse(pause.IsOpen);
        }

        // 멈춘 동안에는 단말기를 쓰지 않는다.
        [UnityTest]
        public IEnumerator E_does_nothing_while_paused_on_the_ship()
        {
            var pause = MakeShipPause();
            yield return BeginAndDismiss();
            Place(new Vector3(2f, 0.05f, 2f), 90f);                 // 장비 단말기 앞
            yield return null;
            pause.Open();
            yield return null;
            yield return Tap(_keyboard.eKey);
            Assert.IsFalse(_armory.IsOpen);
            pause.Close();
        }

        [UnityTest]
        public IEnumerator Ship_settings_offer_start_over()
        {
            var pause = MakeShipPause();
            yield return BeginAndDismiss();
            pause.Open();
            pause.Choose(PauseMenu.Choice.Settings);
            Assert.IsTrue(_settings.StartOverVisible);
            pause.Close();
        }

        IntroScreen WireIntro()
        {
            var intro = new GameObject("Intro").AddComponent<IntroScreen>();
            intro.transform.SetParent(_root.transform);
            TestRig.SetField(_ship, "intro", intro);
            return intro;
        }

        // 처음 출동: 이야기 인트로 → 조작법.
        [UnityTest]
        public IEnumerator First_launch_shows_intro_then_controls()
        {
            var intro = WireIntro();
            _ship.Begin(new Progress(), null);
            yield return null;
            Assert.IsTrue(intro.IsOpen);
            Assert.IsFalse(_message.IsOpen);
            Assert.IsTrue(_ship.ScreenOpen);
            intro.Skip();
            yield return null;
            Assert.IsTrue(_message.IsOpen);
            Assert.AreEqual(ControlsText.Title, _message.TitleText);
        }

        [UnityTest]
        public IEnumerator Intro_blocks_the_pause_menu()
        {
            var intro = WireIntro();
            var pause = MakeShipPause();
            _ship.Begin(new Progress(), null);
            yield return new WaitForSecondsRealtime(0.3f);      // 뜨자마자 누른 Esc는 인트로가 무시한다
            yield return Tap(_keyboard.escapeKey);              // 인트로를 건너뛰는 Esc
            Assert.IsFalse(intro.IsOpen);
            Assert.IsFalse(pause.IsOpen);
        }

        [UnityTest]
        public IEnumerator Title_intro_returns_to_title()
        {
            var intro = WireIntro();
            int loads = 0;
            _ship.Open(() => { loads++; return new Progress(); }, null);
            yield return null;
            _title.Choose(TitleScreen.Choice.Intro);
            yield return null;
            Assert.IsTrue(intro.IsOpen);
            Assert.IsFalse(_title.IsOpen);
            intro.Skip();
            yield return null;
            Assert.IsTrue(_title.IsOpen);
            Assert.AreEqual(0, loads);
        }

        [UnityTest]
        public IEnumerator Waking_after_dying_at_the_nest_core()
        {
            _ship.Begin(Progress.FromData(new ProgressData { sorties = 5 }), new RunResult { Depth = 10, AtNestCore = true });
            yield return null;
            StringAssert.Contains("둥지 중심에서 전사", _message.BodyText);
        }
    }
}
