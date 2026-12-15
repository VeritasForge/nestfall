using System.Collections;
using System.Collections.Generic;
using Colony.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 보급품 카드 화면: 카드 3장을 보이는 동안 게임을 멈추고, 클릭이나 1·2·3 키로 하나를 고르면 닫힌다.
    // 키 입력은 입력 패키지의 검사 도구로 흉내 낸다(실제 키보드와 따로 노는 가짜 키보드).
    public class SupplyScreenTests : InputTestFixture
    {
        static readonly UpgradeDef[] Options =
        {
            UpgradeCatalog.Get(UpgradeId.HighVelocityRounds),
            UpgradeCatalog.Get(UpgradeId.LightGear),
            UpgradeCatalog.Get(UpgradeId.Leech),
        };

        Keyboard _keyboard;
        SupplyScreen _screen;
        List<UpgradeDef> _chosen;

        public override void Setup()
        {
            // 앞 검사들이 켠 입력의 "처음 상태 확인"이 실제 입력 장치에서 아직 남아 있으면, 검사용 입력 장치로 바뀐 뒤
            // 첫 갱신에서 ArgumentNullException(statePtr)이 난다(이 검사 묶음이 다른 묶음 뒤에 돌 때만 가끔). 바꾸기 전에 끝낸다.
            InputSystem.Update();
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _screen = new GameObject("Supplies").AddComponent<SupplyScreen>();
            _chosen = new List<UpgradeDef>();
        }

        public override void TearDown()
        {
            Object.Destroy(_screen.gameObject);
            Time.timeScale = 1f;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Shows_three_cards_and_pauses_the_game()
        {
            yield return null;
            Assert.IsFalse(_screen.IsOpen);
            _screen.Show(Options, card => _chosen.Add(card));
            yield return null;
            Assert.IsTrue(_screen.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(3, _screen.OptionCount);
            Assert.AreEqual("고속탄", _screen.OptionTitle(0));
            Assert.AreEqual("가벼운 장비", _screen.OptionTitle(1));
            Assert.AreEqual("흡혈", _screen.OptionTitle(2));
        }

        [UnityTest]
        public IEnumerator Choosing_closes_and_reports_once()
        {
            _screen.Show(Options, card => _chosen.Add(card));
            yield return null;
            _screen.Choose(1);
            _screen.Choose(0);
            Assert.AreEqual(1, _chosen.Count);
            Assert.AreSame(Options[1], _chosen[0]);
            Assert.IsFalse(_screen.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Number_key_picks_a_card()
        {
            Press(_keyboard.digit1Key);                    // 닫혀 있을 때의 키는 무시
            Release(_keyboard.digit1Key);
            yield return null;
            _screen.Show(Options, card => _chosen.Add(card));
            yield return new WaitForSecondsRealtime(0.5f);            // 뜨자마자 누른 키는 무시하므로 잠시 뒤에
            Assert.AreEqual(0, _chosen.Count);
            Press(_keyboard.digit2Key);
            yield return null;
            Assert.AreEqual(1, _chosen.Count);
            Assert.AreSame(Options[1], _chosen[0]);
            Assert.IsFalse(_screen.IsOpen);
        }

        [UnityTest]
        public IEnumerator Input_right_after_opening_is_ignored()
        {
            _screen.Show(Options, card => _chosen.Add(card));
            yield return null;
            Press(_keyboard.digit2Key);                                // 무기를 바꾸려던 2 키(또는 쏘던 클릭)
            Release(_keyboard.digit2Key);
            yield return null;
            Assert.AreEqual(0, _chosen.Count);
            Assert.IsTrue(_screen.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            Press(_keyboard.digit3Key);
            yield return null;
            Assert.AreEqual(1, _chosen.Count);
            Assert.AreSame(Options[2], _chosen[0]);
        }

        [UnityTest]
        public IEnumerator Reroll_is_used_once_and_respects_the_input_delay()
        {
            int rerolls = 0;
            _screen.Show(Options, card => _chosen.Add(card), () => rerolls++, 1);
            yield return null;
            Assert.IsTrue(_screen.RerollVisible);
            Press(_keyboard.rKey);                                   // 뜨자마자 누른 R(재장전하던 손가락)
            Release(_keyboard.rKey);
            yield return null;
            Assert.AreEqual(0, rerolls);
            yield return new WaitForSecondsRealtime(0.5f);
            Press(_keyboard.rKey);
            Release(_keyboard.rKey);
            yield return null;
            Assert.AreEqual(1, rerolls);
            Assert.IsFalse(_screen.RerollVisible);                   // 한 번 쓰면 다시 보일 때까지 숨는다
            Press(_keyboard.rKey);
            Release(_keyboard.rKey);
            yield return null;
            Assert.AreEqual(1, rerolls);
            Assert.IsTrue(_screen.IsOpen);                           // 다시 뽑기는 화면을 닫지 않는다
        }

        [UnityTest]
        public IEnumerator No_reroll_option_without_rerolls()
        {
            _screen.Show(Options, card => _chosen.Add(card));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(_screen.RerollVisible);
            _screen.Reroll();
            Assert.IsTrue(_screen.IsOpen);
            Assert.AreEqual(0, _chosen.Count);
        }
    }
}
