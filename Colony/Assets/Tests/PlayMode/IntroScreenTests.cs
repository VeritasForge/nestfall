using System.Collections;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 이야기 인트로: 장면 네 장. 클릭·Space로 다음 장(장마다 0.4초 뒤부터), Esc로 전체를 건너뛴다. 끝나면 한 번만 알린다.
    public class IntroScreenTests : InputTestFixture
    {
        Keyboard _keyboard;
        Mouse _mouse;
        IntroScreen _intro;
        int _done;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _intro = new GameObject("Intro").AddComponent<IntroScreen>();
            _done = 0;
        }

        public override void TearDown()
        {
            Object.Destroy(_intro.gameObject);
            base.TearDown();
        }

        IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Click_moves_to_the_next_page()
        {
            _intro.Show(() => _done++);
            Assert.IsTrue(_intro.IsOpen);
            Assert.AreEqual(0, _intro.PageIndex);
            Assert.AreEqual(Story.IntroPages[0].Text, _intro.PageText);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tap(_mouse.leftButton);
            Assert.AreEqual(1, _intro.PageIndex);
            Assert.AreEqual(Story.IntroPages[1].Text, _intro.PageText);
        }

        [UnityTest]
        public IEnumerator Esc_skips_the_whole_intro()
        {
            _intro.Show(() => _done++);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_intro.IsOpen);
            Assert.AreEqual(1, _done);
        }

        [UnityTest]
        public IEnumerator Last_page_click_finishes_once()
        {
            _intro.Show(() => _done++);
            for (int i = 0; i < _intro.PageCount; i++)
            {
                yield return new WaitForSecondsRealtime(0.45f);
                yield return Tap(_keyboard.spaceKey);
            }
            Assert.IsFalse(_intro.IsOpen);
            Assert.AreEqual(1, _done);
            _intro.Next();
            _intro.Skip();
            Assert.AreEqual(1, _done);
        }

        [UnityTest]
        public IEnumerator Press_right_after_a_page_is_ignored()
        {
            _intro.Show(() => _done++);
            yield return Tap(_mouse.leftButton);                 // 뜨자마자
            Assert.AreEqual(0, _intro.PageIndex);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tap(_mouse.leftButton);
            Assert.AreEqual(1, _intro.PageIndex);
            yield return Tap(_mouse.leftButton);                 // 넘긴 직후
            Assert.AreEqual(1, _intro.PageIndex);
        }
    }
}
