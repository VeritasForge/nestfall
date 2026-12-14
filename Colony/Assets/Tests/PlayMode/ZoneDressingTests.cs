using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    // 구역의 겉모습 손잡이: 분위기를 받으면 비상등·작업등의 색과 밝기, 둥지 덮개(앞에서부터 비율만큼), 증기를 바꾼다.
    public class ZoneDressingTests
    {
        GameObject _root;
        ZoneDressing _dressing;
        Light _emergency, _work;
        GameObject[] _growth;
        ParticleSystem _steam;
        AtmosphereTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Zone");
            _root.SetActive(false);
            _emergency = new GameObject("Emergency").AddComponent<Light>();
            _emergency.transform.SetParent(_root.transform);
            _work = new GameObject("Work").AddComponent<Light>();
            _work.transform.SetParent(_root.transform);
            _growth = new GameObject[8];
            for (int i = 0; i < _growth.Length; i++)
            {
                _growth[i] = new GameObject("Growth " + i);
                _growth[i].transform.SetParent(_root.transform);
            }
            _steam = new GameObject("Steam").AddComponent<ParticleSystem>();
            _steam.transform.SetParent(_root.transform);
            _dressing = _root.AddComponent<ZoneDressing>();
            TestRig.SetField(_dressing, "emergencyLights", new[] { _emergency });
            TestRig.SetField(_dressing, "workLights", new[] { _work });
            TestRig.SetField(_dressing, "nestGrowth", _growth);
            TestRig.SetField(_dressing, "steam", new[] { _steam });
            _root.SetActive(true);
            _tuning = ScriptableObject.CreateInstance<AtmosphereTuning>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_tuning);
        }

        [UnityTest]
        public IEnumerator Dressing_follows_the_profile()
        {
            var profile = _tuning.Profile(Colony.Core.AtmosphereKind.Spreading);
            profile.nestCoverage = 0.5f;
            _dressing.Apply(Colony.Core.AtmosphereKind.Spreading, profile);
            yield return null;
            Assert.AreEqual(Colony.Core.AtmosphereKind.Spreading, _dressing.Kind);
            Assert.AreEqual(4, _dressing.NestShown);
            for (int i = 0; i < _growth.Length; i++) Assert.AreEqual(i < 4, _growth[i].activeSelf, "덮개 " + i);   // 앞의 넷
            Assert.AreEqual(profile.emergencyColor, _emergency.color);
            Assert.AreEqual(profile.workLightIntensity, _work.intensity, 0.001f);
            Assert.IsFalse(_steam.gameObject.activeSelf);                    // 증기는 비상등 구역에서만

            _dressing.Apply(Colony.Core.AtmosphereKind.Emergency, _tuning.Profile(Colony.Core.AtmosphereKind.Emergency));
            yield return null;
            Assert.AreEqual(0, _dressing.NestShown);
            Assert.IsTrue(_steam.gameObject.activeSelf);
        }
    }
}
