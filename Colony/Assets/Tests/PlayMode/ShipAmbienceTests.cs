using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 수송선의 엔진 소리: 늘 낮게 돌고, 크기는 설정의 효과음 크기를 따른다. 창밖 행성은 아주 천천히 돈다.
    public class ShipAmbienceTests
    {
        GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("TestRoot");

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            SoundBoard.SfxVolume = 1f;
        }

        ShipAmbience MakeAmbience()
        {
            var holder = new GameObject("Ambience");
            holder.SetActive(false);
            holder.transform.SetParent(_root.transform);
            holder.AddComponent<AudioListener>();
            holder.AddComponent<AudioSource>();
            var ambience = holder.AddComponent<ShipAmbience>();
            TestRig.SetField(ambience, "hum", AudioClip.Create("hum", 44100, 1, 44100, false));
            holder.SetActive(true);
            return ambience;
        }

        [UnityTest]
        public IEnumerator Ambience_volume_follows_the_effects_volume()
        {
            var ambience = MakeAmbience();
            var source = ambience.GetComponent<AudioSource>();
            yield return null;
            Assert.AreEqual(0.35f, source.volume, 0.001f);
            SoundBoard.SfxVolume = 0.4f;
            yield return null;
            Assert.AreEqual(0.14f, source.volume, 0.001f);
            SoundBoard.SfxVolume = 0f;
            yield return null;
            Assert.AreEqual(0f, source.volume, 0.001f);
        }

        [UnityTest]
        public IEnumerator Ambience_loops()
        {
            var ambience = MakeAmbience();
            yield return null;
            var source = ambience.GetComponent<AudioSource>();
            Assert.IsTrue(source.loop);
            Assert.IsTrue(source.isPlaying);
            Assert.AreEqual(0f, source.spatialBlend);
        }

        [UnityTest]
        public IEnumerator Spin_turns_slowly()
        {
            var planet = new GameObject("Planet");
            planet.transform.SetParent(_root.transform);
            planet.AddComponent<Spin>();
            float start = planet.transform.eulerAngles.y;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0.6f, Mathf.DeltaAngle(start, planet.transform.eulerAngles.y), 0.2f);
        }
    }
}
