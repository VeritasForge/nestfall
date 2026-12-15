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
        int _launches;

        public override void Setup()
        {
            // 앞 검사들이 켠 입력의 "처음 상태 확인"이 실제 입력 장치에서 아직 남아 있으면, 검사용 입력 장치로 바뀐 뒤
            // 첫 갱신에서 ArgumentNullException(statePtr)이 난다(이 검사 묶음이 다른 묶음 뒤에 돌 때만 가끔). 바꾸기 전에 끝낸다.
            InputSystem.Update();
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
            TestRig.SetField(_ship, "autoStart", false);
            holder.SetActive(true);
            _launches = 0;
            _ship.LaunchAction = () => _launches++;
            Physics.SyncTransforms();
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            RunHandoff.LastResult = null;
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
                Assert.AreEqual("샘플 140", _hud.SamplesText);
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

        [UnityTest]
        public IEnumerator Waking_after_dying_at_the_nest_core()
        {
            _ship.Begin(Progress.FromData(new ProgressData { sorties = 5 }), new RunResult { Depth = 10, AtNestCore = true });
            yield return null;
            StringAssert.Contains("둥지 중심에서 전사", _message.BodyText);
        }
    }
}
