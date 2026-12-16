using NUnit.Framework;
using UnityEngine;

namespace Colony.Game.Tests
{
    // 설정 값: 효과음·음악 크기(0~1, 기본 1)와 화면 모드(기본 전체 화면)를 PlayerPrefs에 두고, 바꾸면 소리 장치에 바로 넣는다.
    // 검사는 Jay의 설정을 건드리지 않게 검사용 접두사를 쓰고 지운다.
    public class GameSettingsTests
    {
        const string Prefix = "Test.Settings.";

        [SetUp]
        public void SetUp() => new GameSettings(Prefix).DeleteAll();

        [TearDown]
        public void TearDown()
        {
            new GameSettings(Prefix).DeleteAll();
            SoundBoard.SfxVolume = 1f;
            MusicPlayer.Volume = MusicPlayer.FullVolume;
            ScreenBrightness.ResetOnPlay();
        }

        [Test]
        public void Default_volumes_are_full()
        {
            var settings = new GameSettings(Prefix);
            Assert.AreEqual(1f, settings.SfxPercent);
            Assert.AreEqual(1f, settings.MusicPercent);
            Assert.IsTrue(settings.Fullscreen);
        }

        [Test]
        public void Volumes_are_kept()
        {
            var settings = new GameSettings(Prefix);
            settings.SfxPercent = 0.3f;
            settings.MusicPercent = 0.6f;
            settings.Fullscreen = false;
            var again = new GameSettings(Prefix);
            Assert.AreEqual(0.3f, again.SfxPercent, 0.001f);
            Assert.AreEqual(0.6f, again.MusicPercent, 0.001f);
            Assert.IsFalse(again.Fullscreen);
        }

        [Test]
        public void Zero_volume_is_kept()
        {
            new GameSettings(Prefix).SfxPercent = 0f;
            Assert.AreEqual(0f, new GameSettings(Prefix).SfxPercent);
        }

        [Test]
        public void Volumes_reach_the_sound_players()
        {
            var settings = new GameSettings(Prefix);
            settings.SfxPercent = 0.4f;
            settings.MusicPercent = 0.5f;
            Assert.AreEqual(0.4f, SoundBoard.SfxVolume, 0.001f);
            Assert.AreEqual(0.25f, MusicPlayer.Volume, 0.001f);
        }

        [Test]
        public void Values_outside_0_to_1_are_clamped()
        {
            var settings = new GameSettings(Prefix);
            settings.SfxPercent = 1.5f;
            Assert.AreEqual(1f, settings.SfxPercent);
            settings.MusicPercent = -0.2f;
            Assert.AreEqual(0f, settings.MusicPercent);
        }

        [Test]
        public void Default_sensitivity_key_is_the_players()
        {
            Assert.AreEqual("Colony.MouseSensitivity", GameSettings.Default.SensitivityKey);
        }

        // 화면 밝기: 0~1, 기본 0.5(밝기 보정 +0.8단계). 0은 +0.3, 1은 +1.6.
        [Test]
        public void Default_brightness_is_half()
        {
            Assert.AreEqual(0.5f, new GameSettings(Prefix).BrightnessPercent);
        }

        [Test]
        public void Zero_brightness_is_kept()
        {
            new GameSettings(Prefix).BrightnessPercent = 0f;
            Assert.AreEqual(0f, new GameSettings(Prefix).BrightnessPercent);
        }

        [Test]
        public void Exposure_follows_the_design()
        {
            Assert.AreEqual(0.3f, GameSettings.ExposureFor(0f), 0.001f);
            Assert.AreEqual(0.55f, GameSettings.ExposureFor(0.25f), 0.001f);
            Assert.AreEqual(0.8f, GameSettings.ExposureFor(0.5f), 0.001f);
            Assert.AreEqual(1.2f, GameSettings.ExposureFor(0.75f), 0.001f);
            Assert.AreEqual(1.6f, GameSettings.ExposureFor(1f), 0.001f);
        }

        [Test]
        public void Brightness_reaches_the_screen()
        {
            new GameSettings(Prefix).BrightnessPercent = 1f;
            Assert.AreEqual(1.6f, ScreenBrightness.Exposure, 0.001f);
        }
    }
}
