using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 설정 화면: 효과음·음악 크기, 마우스 감도 막대와 화면 모드. 바꾸면 바로 반영되고 저장된다.
    // "처음부터 다시"는 처리할 곳이 있을 때만 보이고, 한 번 더 묻는다. Esc는 질문을 먼저 닫고, 그다음 화면을 닫는다.
    public class SettingsScreenTests : InputTestFixture
    {
        const string Prefix = "Test.Settings.";
        const string LookKey = "Test.Settings.Look";

        Keyboard _keyboard;
        GameObject _root;
        Player _player;
        SettingsScreen _screen;
        GameSettings _settings;
        int _closed;
        int _startOvers;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _root = new GameObject("TestRoot");
            _player = TestRig.MakePlayer(_root.transform, Vector3.zero, sensitivityKey: LookKey);
            _screen = new GameObject("Settings").AddComponent<SettingsScreen>();
            _screen.transform.SetParent(_root.transform);
            _settings = new GameSettings(Prefix);
            _settings.DeleteAll();
            _closed = 0;
            _startOvers = 0;
        }

        public override void TearDown()
        {
            Object.Destroy(_root);
            _settings.DeleteAll();
            PlayerPrefs.DeleteKey(LookKey);
            SoundBoard.SfxVolume = 1f;
            MusicPlayer.Volume = MusicPlayer.FullVolume;
            ScreenBrightness.ResetOnPlay();
            base.TearDown();
        }

        void Open(bool withStartOver = true)
        {
            _screen.Show(_settings, _player.Look, withStartOver ? () => _startOvers++ : null, () => _closed++);
        }

        IEnumerator Tap(KeyControl key)
        {
            Press(key);
            yield return null;
            Release(key);
            yield return null;
        }

        [Test]
        public void Show_reads_the_current_values()
        {
            _settings.SfxPercent = 0.3f;
            _settings.MusicPercent = 0.7f;
            _player.Look.SetSensitivity(0.8f);
            Open();
            Assert.IsTrue(_screen.IsOpen);
            Assert.AreEqual(0.3f, _screen.SfxValue, 0.001f);
            Assert.AreEqual(0.7f, _screen.MusicValue, 0.001f);
            Assert.AreEqual(0.8f, _screen.SensitivityValue, 0.001f);
        }

        [Test]
        public void Moving_a_slider_saves_and_applies()
        {
            Open();
            _screen.SetSfx(0.2f);
            Assert.AreEqual(0.2f, _settings.SfxPercent, 0.001f);
            Assert.AreEqual(0.2f, SoundBoard.SfxVolume, 0.001f);
            _screen.SetMusic(0.4f);
            Assert.AreEqual(0.2f, MusicPlayer.Volume, 0.001f);
        }

        [Test]
        public void Sensitivity_slider_moves_the_look_and_is_saved()
        {
            Open();
            _screen.SetSensitivity(1.5f);
            Assert.AreEqual(1.5f, _player.Look.Sensitivity, 0.001f);
            Assert.AreEqual(1.5f, PlayerPrefs.GetFloat(_settings.SensitivityKey), 0.001f);
        }

        [Test]
        public void Sensitivity_slider_is_limited()
        {
            Open();
            _screen.SetSensitivity(5f);
            Assert.AreEqual(2f, _player.Look.Sensitivity, 0.001f);
            _screen.SetSensitivity(0f);
            Assert.AreEqual(0.05f, _player.Look.Sensitivity, 0.001f);
        }

        [Test]
        public void Fullscreen_choice_is_saved()
        {
            Open();
            _screen.SetFullscreen(false);
            Assert.IsFalse(_screen.FullscreenSelected);
            Assert.IsFalse(new GameSettings(Prefix).Fullscreen);
        }

        [Test]
        public void Start_over_is_hidden_without_a_handler()
        {
            Open(withStartOver: false);
            Assert.IsFalse(_screen.StartOverVisible);
            Open();
            Assert.IsTrue(_screen.StartOverVisible);
        }

        [Test]
        public void Start_over_asks_first_and_no_keeps_everything()
        {
            Open();
            _screen.AskStartOver();
            Assert.IsTrue(_screen.ConfirmOpen);
            Assert.AreEqual(0, _startOvers);
            _screen.AnswerStartOver(false);
            Assert.IsFalse(_screen.ConfirmOpen);
            Assert.AreEqual(0, _startOvers);
            Assert.IsTrue(_screen.IsOpen);
        }

        [Test]
        public void Start_over_yes_calls_the_handler_once()
        {
            Open();
            _screen.AskStartOver();
            _screen.AnswerStartOver(true);
            _screen.AnswerStartOver(true);
            Assert.AreEqual(1, _startOvers);
        }

        [UnityTest]
        public IEnumerator Esc_closes_the_question_before_the_screen()
        {
            Open();
            yield return new WaitForSecondsRealtime(0.5f);
            _screen.AskStartOver();
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_screen.ConfirmOpen);
            Assert.IsTrue(_screen.IsOpen);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(_screen.IsOpen);
            Assert.AreEqual(1, _closed);
            Assert.AreEqual(0, _startOvers);
        }

        [UnityTest]
        public IEnumerator Esc_right_after_opening_is_ignored()
        {
            Open();
            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(_screen.IsOpen);
        }

        // 효과음 막대를 움직이면 그 크기로 딸깍 소리를 한 번 낸다(설계: 바꾸면 그 자리에서 바로 들린다). 끄는 동안 너무 잦지 않게 0.15초에 한 번.
        [UnityTest]
        public IEnumerator Sfx_slider_plays_a_preview_click()
        {
            var bank = ScriptableObject.CreateInstance<SoundBank>();
            bank.entries = new[] { new SoundEntry { cue = SoundCue.UiClick, clips = new[] { AudioClip.Create("click", 4410, 1, 44100, false) }, maxPerFrame = 4 } };
            var board = new GameObject("Sound");
            board.SetActive(false);
            board.transform.SetParent(_root.transform);
            TestRig.SetField(board.AddComponent<SoundBoard>(), "bank", bank);
            board.SetActive(true);
            int clicks = 0;
            System.Action<SoundCue> count = cue => { if (cue == SoundCue.UiClick) clicks++; };
            SoundBoard.Played += count;
            try
            {
                Open();
                yield return null;
                _screen.SetSfx(0.5f);
                _screen.SetSfx(0.4f);
                Assert.AreEqual(1, clicks);
                yield return new WaitForSecondsRealtime(0.2f);
                _screen.SetSfx(0.3f);
                Assert.AreEqual(2, clicks);
                _screen.SetMusic(0.3f);
                Assert.AreEqual(2, clicks);                       // 음악 막대는 음악으로 들린다
            }
            finally
            {
                SoundBoard.Played -= count;
                Object.Destroy(bank);
            }
        }

        [Test]
        public void Brightness_slider_saves_and_applies()
        {
            Open();
            Assert.AreEqual(0.5f, _screen.BrightnessValue, 0.001f);
            _screen.SetBrightness(0.8f);
            Assert.AreEqual(0.8f, _settings.BrightnessPercent, 0.001f);
            Assert.AreEqual(GameSettings.ExposureFor(0.8f), ScreenBrightness.Exposure, 0.001f);
        }
    }
}
