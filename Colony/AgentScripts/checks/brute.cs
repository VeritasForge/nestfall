// 큰 생물: 웨이브를 끄고 앞쪽 비스듬히 약 8m(방 가운데 상자를 피한 빈 바닥)에 하나 꺼내, 가만히 선 플레이어에게 돌진(25)과 내리찍기(30)가 차례로 들어가는지 본다.
// 돌진 예고 중에 에디터를 멈춰 캡처할 수 있게 한다.
using UnityEngine;
using UnityEditor;
using Colony.Core;
using Colony.Game;

Object.FindAnyObjectByType<WaveSpawner>().enabled = false;
foreach (var early in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.Destroy(early.gameObject);
await Wait.Until(() => Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Length == 0);
var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Brute.prefab");
var tuning = AssetDatabase.LoadAssetAtPath<BruteTuning>("Assets/Game/Tuning/Brute.asset");
var brute = Object.Instantiate(prefab, p.transform.position + p.transform.forward * 7f + p.transform.right * 4f, Quaternion.identity).GetComponent<EnemyBrute>();
brute.Init(tuning, p.Body);

var log = new System.Collections.Generic.List<string>();
var last = BruteAction.Approach;
int lastHealth = p.Body.Health.Current;
float start = Time.time, end = Time.time + 5f;
await Wait.Until(() =>
{
    if (brute.Action != last) { last = brute.Action; log.Add($"{Time.time - start:F1}s {last}"); }
    if (p.Body.Health.Current != lastHealth) { log.Add($"{Time.time - start:F1}s 체력 {lastHealth}→{p.Body.Health.Current}"); lastHealth = p.Body.Health.Current; }
    return Time.time > end;
}, timeoutMs: 8000, pollMs: 1);
return $"길 위={brute.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh} | " + string.Join(" | ", log);
