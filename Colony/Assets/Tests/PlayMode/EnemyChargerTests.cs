using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Colony.Game.Tests
{
    public class EnemyChargerTests
    {
        GameObject _root;
        EnemyTuning _tuning;
        Damageable _target;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            TestRig.MakeNavFloor(_root.transform, 30f);
            var target = new GameObject("Target");
            target.transform.SetParent(_root.transform);
            _target = target.AddComponent<Damageable>();
            _target.Init(100);
            _tuning = ScriptableObject.CreateInstance<EnemyTuning>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_tuning);
        }

        EnemyCharger Spawn(Vector3 position)
        {
            var enemy = new GameObject("Charger");
            enemy.transform.SetParent(_root.transform);
            enemy.transform.position = position;
            var charger = enemy.AddComponent<EnemyCharger>();
            charger.Init(_tuning, _target);
            return charger;
        }

        [UnityTest]
        public IEnumerator Charger_runs_toward_the_target()
        {
            _target.transform.position = new Vector3(0f, 0f, 10f);
            var charger = Spawn(Vector3.zero);
            yield return new WaitForSeconds(1f);            // moveSpeed 6 → 약 6m (가속 시간 포함 4m 이상)
            float distance = Vector3.Distance(charger.transform.position, _target.transform.position);
            Assert.Less(distance, 6f);
            Assert.AreEqual(100, _target.Health.Current);   // 아직 닿지 않았다
        }

        [UnityTest]
        public IEnumerator Charger_in_range_hits_at_the_attack_interval()
        {
            _target.transform.position = new Vector3(0f, 0f, 1f);   // attackRange 1.6 안
            Spawn(Vector3.zero);
            yield return new WaitForSeconds(1f);            // 0초와 0.8초에 한 번씩 → 2번
            Assert.AreEqual(80, _target.Health.Current);
        }

        [UnityTest]
        public IEnumerator Killed_charger_reports_death_once_and_stops_hitting()
        {
            _target.transform.position = new Vector3(0f, 0f, 1f);
            var charger = Spawn(Vector3.zero);
            int deaths = 0;
            charger.Died += _ => deaths++;
            yield return null;
            var body = charger.GetComponent<Damageable>();
            body.ApplyDamage(1000);
            body.ApplyDamage(1000);
            Assert.AreEqual(1, deaths);
            int healthAtDeath = _target.Health.Current;
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(charger == null);                 // 죽은 적은 사라진다
            Assert.AreEqual(healthAtDeath, _target.Health.Current);
        }
    }
}
