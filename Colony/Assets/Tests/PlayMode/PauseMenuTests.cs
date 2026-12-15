using System.Collections;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 멈춤 메뉴(Esc): 연 동안 시간이 멈추고 마우스가 풀리며 조작이 꺼진다. 다시 Esc나 "계속"으로 닫는다.
    // 다른 화면이 떠 있거나 조작이 꺼진 동안(전사 뒤, 엔딩)에는 열리지 않는다. 설정·조작법을 보는 동안 메뉴는 숨는다.
    public class PauseMenuTests : InputTestFixture
    {
        const string Prefix = "Test.Pause.";

        Keyboard _keyboard;
        Mouse _mouse;
        GameObject _root;
        Player _player;
        PauseMenu _pause;
        SettingsScreen _settings;
        MessageScreen _controls;
        int _quits;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, Vector3.zero);
            _settings = new GameObject("Settings").AddComponent<SettingsScreen>();
            _settings.transform.SetParent(_root.transform);
            _controls = new GameObject("Controls").AddComponent<MessageScreen>();
            _controls.transform.SetParent(_root.transform);
            _pause = MakePause(_root.transform, _player, _settings, _controls, null, null);
            _pause.Settings = new GameSettings(Prefix);
            _quits = 0;
            _pause.QuitAction = () => _quits++;
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            Time.timeScale = 1f;
            new GameSettings(Prefix).DeleteAll();
            base.TearDown();
        }

        public static PauseMenu MakePause(Transform parent, Player player, SettingsScreen settings, MessageScreen controls,
            RunDirector run, ShipDirector ship)
        {
            var holder = new GameObject("Pause");
            holder.SetActive(false);
            holder.transform.SetParent(parent);
            var pause = holder.AddComponent<PauseMenu>();
            TestRig.SetField(pause, "player", player);
            TestRig.SetField(pause, "settings", settings);
            TestRig.SetField(pause, "controls", controls);
            TestRig.SetField(pause, "run", run);
            TestRig.SetField(pause, "ship", ship);
            holder.SetActive(true);
            return pause;
        }

        IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Esc_opens_and_closes_the_pause_menu()
        {
            yield return null;
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(_pause.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.IsFalse(_player.ControlEnabled);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_pause.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(_player.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator Esc_does_not_open_over_another_screen()
        {
            _player.SetMenuOpen(true);
            yield return null;
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_pause.IsOpen);
        }

        [UnityTest]
        public IEnumerator Esc_does_not_open_after_death()
        {
            _player.SetControlEnabled(false);
            yield return null;
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_pause.IsOpen);
        }

        // "계속"을 누른 클릭은 뗄 때까지 사격이 되지 않는다(멈춤 메뉴를 닫은 클릭이 총을 쏘지 않게).
        [UnityTest]
        public IEnumerator Resume_click_does_not_fire()
        {
            int shots = 0;
            _player.Weapon.Fired += () => shots++;
            Cursor.lockState = CursorLockMode.Locked;
            yield return null;
            if (Cursor.lockState != CursorLockMode.Locked) Assert.Ignore("이 환경에서는 마우스를 잠글 수 없어 사격을 볼 수 없다");
            Press(_mouse.leftButton);                                 // 대조: 메뉴 없이는 쏜다
            yield return null;
            yield return null;
            Release(_mouse.leftButton);
            Assert.Greater(shots, 0);
            yield return new WaitForSecondsRealtime(0.3f);
            _pause.Open();
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            int before = shots;
            _pause.Choose(PauseMenu.Choice.Resume);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(before, shots);
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Controls_choice_shows_the_controls_page()
        {
            _pause.Open();
            yield return null;
            _pause.Choose(PauseMenu.Choice.Controls);
            Assert.IsTrue(_controls.IsOpen);
            Assert.AreEqual(ControlsText.Title, _controls.TitleText);
            Assert.IsFalse(_pause.Visible);
            _controls.Close();
            yield return null;
            Assert.IsTrue(_pause.Visible);
            Assert.IsTrue(_pause.IsOpen);
        }

        [UnityTest]
        public IEnumerator Esc_that_closes_settings_keeps_the_pause_menu()
        {
            _pause.Open();
            yield return null;
            _pause.Choose(PauseMenu.Choice.Settings);
            Assert.IsTrue(_settings.IsOpen);
            Assert.IsFalse(_settings.StartOverVisible);               // 수송선이 아니면 처음부터 다시가 없다
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_settings.IsOpen);
            Assert.IsTrue(_pause.IsOpen);
            Assert.IsTrue(_pause.Visible);
        }

        [Test]
        public void Abandon_is_only_in_a_run()
        {
            Assert.IsFalse(_pause.AbandonVisible);
        }

        [UnityTest]
        public IEnumerator Quit_on_the_ship_just_quits()
        {
            _pause.Open();
            yield return null;
            _pause.Choose(PauseMenu.Choice.Quit);
            Assert.AreEqual(1, _quits);
            Assert.AreEqual(1f, Time.timeScale);
        }

        // 조작법을 닫은 클릭(누를 때 닫힘)은 다시 보인 메뉴의 버튼을 누르지 않는다: 메뉴가 다시 보이면 0.4초를 새로 잰다.
        // (최종 검토에서 찾음 — 이 클릭이 "수송선으로"나 "게임 끄기" 위에서 떼지면 판을 포기하거나 게임이 꺼졌다)
        [UnityTest]
        public IEnumerator Menu_ignores_presses_right_after_the_controls_page_closes()
        {
            _pause.Open();
            yield return new WaitForSecondsRealtime(0.5f);
            _pause.Choose(PauseMenu.Choice.Controls);
            yield return new WaitForSecondsRealtime(0.5f);
            _controls.Close();
            _pause.Press(PauseMenu.Choice.Quit);
            Assert.AreEqual(0, _quits);
            Assert.IsTrue(_pause.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            _pause.Press(PauseMenu.Choice.Quit);
            Assert.AreEqual(1, _quits);
        }
    }
}
