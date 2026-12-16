using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 안내 글 화면(출동 안내, 깨어남 글): 클릭·E·Esc로 닫는다. 뜨자마자 누른 입력은 무시하고, 닫힘은 한 번만 알린다.
    public class MessageScreenTests : InputTestFixture
    {
        Mouse _mouse;
        MessageScreen _screen;
        int _closed;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();
            _screen = new GameObject("Message").AddComponent<MessageScreen>();
            _closed = 0;
        }

        public override void TearDown()
        {
            Object.Destroy(_screen.gameObject);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Click_right_after_opening_is_ignored_then_closes()
        {
            // 화면을 처음 그리는 프레임은 길 수 있다(글꼴 준비). 그 프레임이 0.4초를 넘으면 "뜨자마자"가 아니게 되므로
            // 한 번 띄웠다 닫아 준비를 끝낸 뒤에 잰다.
            _screen.Show("준비", "준비", null);
            yield return null;
            _screen.Close();
            yield return null;
            _screen.Show("제목", "본문", () => _closed++);
            yield return null;
            Assert.IsTrue(_screen.IsOpen);
            Assert.AreEqual("제목", _screen.TitleText);
            Assert.AreEqual("본문", _screen.BodyText);
            Press(_mouse.leftButton);                                // 쏘던 손가락
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(_screen.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsFalse(_screen.IsOpen);
            Assert.AreEqual(1, _closed);
            _screen.Close();
            Assert.AreEqual(1, _closed);
        }
    }
}
