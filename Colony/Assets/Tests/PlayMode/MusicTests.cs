using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 음악: 장면이 바뀌어도 살아 있는 MusicPlayer 하나가 곡을 1초 동안 겹치며 바꾼다.
    // 겹치는 동안 두 곡의 크기 합은 음악 크기를 넘지 않고, 끝나면 앞 곡은 멈춘다.
    public class MusicTests
    {
        public static MusicPlayer MakeMusic()
        {
            var holder = new GameObject("Music");
            holder.SetActive(false);
            var music = holder.AddComponent<MusicPlayer>();
            TestRig.SetField(music, "ship", AudioClip.Create("ship", 44100 * 4, 2, 44100, false));
            TestRig.SetField(music, "combat", AudioClip.Create("combat", 44100 * 4, 2, 44100, false));
            TestRig.SetField(music, "ending", AudioClip.Create("ending", 44100 * 4, 2, 44100, false));
            holder.SetActive(true);
            return music;
        }

        // 장면이 바뀌어도 남는 오브젝트라 검사마다 지운다.
        public static void ClearMusic()
        {
            foreach (var music in Object.FindObjectsByType<MusicPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(music.gameObject);
        }

        [TearDown]
        public void TearDown() => ClearMusic();

        static float TotalVolume(MusicPlayer music)
        {
            float sum = 0f;
            foreach (var source in music.GetComponentsInChildren<AudioSource>())
                if (source.isPlaying) sum += source.volume;
            return sum;
        }

        // 설정에서 음악 크기를 바꾸면 이미 틀고 있는 곡에도 바로 들린다.
        [UnityTest]
        public IEnumerator Volume_change_reaches_the_playing_track()
        {
            var music = MakeMusic();
            MusicPlayer.Play(MusicTrack.Ship);
            yield return new WaitForSecondsRealtime(MusicPlayer.FadeSeconds + 0.2f);
            try
            {
                MusicPlayer.Volume = 0.1f;
                yield return null;
                Assert.AreEqual(0.1f, TotalVolume(music), 0.001f);
            }
            finally
            {
                MusicPlayer.Volume = MusicPlayer.FullVolume;
            }
        }

        [UnityTest]
        public IEnumerator Music_changes_cleanly_on_scene_change()
        {
            var music = MakeMusic();
            MusicPlayer.Play(MusicTrack.Combat);
            Assert.AreEqual(MusicTrack.Combat, MusicPlayer.Current);
            yield return new WaitForSecondsRealtime(MusicPlayer.FadeSeconds + 0.2f);
            Assert.AreEqual(MusicPlayer.Volume, TotalVolume(music), 0.01f);

            MusicPlayer.Play(MusicTrack.Ending);
            Assert.AreEqual(MusicTrack.Ending, MusicPlayer.Current);
            int playingWhileFading = 0;
            float end = Time.realtimeSinceStartup + MusicPlayer.FadeSeconds * 0.8f;
            while (Time.realtimeSinceStartup < end)
            {
                Assert.LessOrEqual(TotalVolume(music), MusicPlayer.Volume + 0.001f);   // 겹쳐도 커지지 않는다
                int playing = 0;
                foreach (var source in music.GetComponentsInChildren<AudioSource>()) if (source.isPlaying) playing++;
                playingWhileFading = Mathf.Max(playingWhileFading, playing);
                yield return null;
            }
            Assert.AreEqual(2, playingWhileFading);                                 // 실제로 겹쳤다
            yield return new WaitForSecondsRealtime(0.5f);
            int stillPlaying = 0;
            foreach (var source in music.GetComponentsInChildren<AudioSource>())
                if (source.isPlaying)
                {
                    stillPlaying++;
                    Assert.AreEqual("ending", source.clip.name);
                }
            Assert.AreEqual(1, stillPlaying);                                       // 앞 곡은 멈췄다
        }

        [UnityTest]
        public IEnumerator Same_track_keeps_playing()
        {
            var music = MakeMusic();
            MusicPlayer.Play(MusicTrack.Ship);
            yield return new WaitForSecondsRealtime(0.5f);
            AudioSource playing = null;
            foreach (var source in music.GetComponentsInChildren<AudioSource>()) if (source.isPlaying) playing = source;
            float time = playing.time;
            MusicPlayer.Play(MusicTrack.Ship);
            yield return null;
            Assert.IsTrue(playing.isPlaying);
            Assert.GreaterOrEqual(playing.time, time);                              // 처음부터 다시 틀지 않는다
        }

        [UnityTest]
        public IEnumerator The_next_scene_keeps_the_playing_music()
        {
            var first = MakeMusic();
            MusicPlayer.Play(MusicTrack.Combat);
            yield return null;
            var second = MakeMusic();                                               // 다음 장면에도 하나 있다
            yield return null;
            Assert.IsTrue(second == null);                                          // 새것은 물러나고
            Assert.IsTrue(first != null);
            Assert.AreEqual(MusicTrack.Combat, MusicPlayer.Current);                // 틀던 곡이 이어진다
        }
    }
}
