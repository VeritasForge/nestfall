using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 강하 장면: 판을 시작할 때 3~5초 동안 시간을 멈추고 조작을 끈 채 행성이 다가오다 쿵 하고 내린다. 클릭·Space·Esc로 바로 걷힌다.
    // 끝나면 장면 전의 시간·조작 상태로 돌아간다(선발 보급 카드가 떠 있었으면 그대로). 확인 스크립트는 Disabled로 끈다.
    public class DropSequenceTests : InputTestFixture
    {
        Keyboard _keyboard;
        Mouse _mouse;
        GameObject _root;
        Player _player;
        DropSequence _drop;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            DropSequence.ResetOnPlay();
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, Vector3.zero);
            var holder = new GameObject("Drop");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            _drop = holder.AddComponent<DropSequence>();
            TestRig.SetField(_drop, "player", _player);
            holder.SetActive(true);
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            Time.timeScale = 1f;
            DropSequence.ResetOnPlay();
            base.TearDown();
        }

        IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        IEnumerator WaitUntilDone(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (_drop.Playing && Time.realtimeSinceStartup < end) yield return null;
        }

        [UnityTest]
        public IEnumerator Drop_plays_then_returns_control()
        {
            yield return null;
            _drop.Play();
            Assert.IsTrue(_drop.Playing);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsFalse(_player.ControlEnabled);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsTrue(_drop.Playing, "3초 넘게 이어진다");
            yield return WaitUntilDone(3f);
            Assert.IsFalse(_drop.Playing, "5초 안에 끝난다");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(_player.ControlEnabled);
        }

        [UnityTest]
        public IEnumerator Click_that_skipped_does_not_fire_until_released()
        {
            Cursor.lockState = CursorLockMode.Locked;               // 사격 입력은 마우스가 잡혀 있을 때만 받는다
            yield return null;
            if (Cursor.lockState != CursorLockMode.Locked) Assert.Ignore("이 환경에서는 마우스를 잠글 수 없어 사격 입력을 볼 수 없다");
            int fired = 0;
            _player.Weapon.Fired += () => fired++;
            _drop.Play();
            yield return new WaitForSecondsRealtime(0.3f);
            Press(_mouse.leftButton);                               // 넘기는 클릭을 누른 채로
            yield return WaitUntilDone(1f);
            Assert.IsFalse(_drop.Playing);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, fired, "넘긴 클릭은 사격이 아니다");
            Release(_mouse.leftButton);
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            Release(_mouse.leftButton);
            Assert.AreEqual(1, fired, "뗐다가 다시 누르면 쏜다");
        }

        [UnityTest]
        public IEnumerator Any_key_skips_quickly()
        {
            yield return null;
            _drop.Play();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Tap(_keyboard.spaceKey);
            yield return WaitUntilDone(1f);
            Assert.IsFalse(_drop.Playing);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void Disabled_flag_skips_the_drop()
        {
            DropSequence.Disabled = true;
            _drop.Play();
            Assert.IsFalse(_drop.Playing);
            Assert.AreEqual(1f, Time.timeScale);
        }

        // 선발 보급 해금: 판 시작에 카드 화면(시간 멈춤, 조작 꺼짐)이 이미 떠 있다 → 장면이 끝나도 그 상태 그대로.
        [UnityTest]
        public IEnumerator Drop_restores_a_supply_screen_state()
        {
            yield return null;
            Time.timeScale = 0f;
            _player.SetMenuOpen(true);
            _drop.Play();
            _drop.Skip();
            yield return WaitUntilDone(1f);
            Assert.IsFalse(_drop.Playing);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsFalse(_player.ControlEnabled);
            Assert.IsTrue(_player.MenuOpen);
            _player.SetMenuOpen(false);
        }

        [UnityTest]
        public IEnumerator Drop_blocks_the_pause_menu()
        {
            var pause = PauseMenuTests.MakePause(_root.transform, _player, null, null, null, null);
            yield return null;
            _drop.Play();
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(pause.IsOpen);
            yield return WaitUntilDone(1f);
            yield return null;
            Assert.IsFalse(pause.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Stop_ends_at_once()
        {
            yield return null;
            _drop.Play();
            _drop.Stop();
            Assert.IsFalse(_drop.Playing);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsTrue(_player.ControlEnabled);
        }
    }
}
