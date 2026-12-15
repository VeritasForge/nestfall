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
            // 앞 검사들이 켠 입력의 "처음 상태 확인"이 실제 입력 장치에서 아직 남아 있으면, 검사용 입력 장치로 바뀐 뒤
            // 첫 갱신에서 ArgumentNullException(statePtr)이 난다(이 검사 묶음이 다른 묶음 뒤에 돌 때만 가끔). 바꾸기 전에 끝낸다.
            InputSystem.Update();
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
