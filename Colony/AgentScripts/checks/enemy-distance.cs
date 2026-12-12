// 적이 플레이어 앞에서 멈추는 거리를 잰다.
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using Colony.Game;

var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Charger.prefab");
var tuning = AssetDatabase.LoadAssetAtPath<EnemyTuning>("Assets/Game/Tuning/Charger.asset");
var enemy = Object.Instantiate(prefab, new Vector3(0f, 0f, 6f), Quaternion.identity).GetComponent<EnemyCharger>();
enemy.Init(tuning, p.Body);
var agent = enemy.GetComponent<NavMeshAgent>();
string log = "";
for (int i = 0; i < 6; i++)
{
    float end = Time.time + 0.6f;
    await Wait.Until(() => Time.time > end);
    Vector3 d = enemy.transform.position - p.transform.position; d.y = 0f;
    log += " t" + i + ":dist=" + d.magnitude.ToString("F2") + ",remain=" + agent.remainingDistance.ToString("F2") + ",stop=" + agent.stoppingDistance.ToString("F2") + ",vel=" + agent.velocity.magnitude.ToString("F1");
}
return log;
