// 점액 생물: 웨이브를 끄고 12m 앞에 하나 꺼내, 가만히 선 플레이어에게 점액을 맞히는지와 거리를 두는지 본다.
// 끝에서 에디터를 멈춰 두므로 바로 캡처할 수 있다(예고 중이면 몸이 늘어나 있다).
using UnityEngine;
using UnityEditor;
using Colony.Game;

Object.FindAnyObjectByType<WaveSpawner>().enabled = false;
foreach (var early in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.Destroy(early.gameObject);
await Wait.Until(() => Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Length == 0);
var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Spitter.prefab");
var tuning = AssetDatabase.LoadAssetAtPath<SpitterTuning>("Assets/Game/Tuning/Spitter.asset");
var spitter = Object.Instantiate(prefab, p.transform.position + p.transform.forward * 12f, Quaternion.identity).GetComponent<EnemySpitter>();
spitter.Init(tuning, p.Body);

float closest = 999f, start = Time.time;
float end = Time.time + 6f;
await Wait.Until(() =>
{
    Vector3 d = spitter.transform.position - p.transform.position; d.y = 0f;
    closest = Mathf.Min(closest, d.magnitude);
    return p.Body.Health.Current < 100 || Time.time > end;
}, timeoutMs: 8000);
float hitAfter = Time.time - start;
end = Time.time + 2.2f;
await Wait.Until(() => spitter.IsWindingUp || Time.time > end, timeoutMs: 4000, pollMs: 1);
bool winding = spitter.IsWindingUp;
UnityEditor.EditorApplication.isPaused = true;
return $"맞음={p.Body.Health.Current < 100} ({hitAfter:F1}초 뒤, 체력 {p.Body.Health.Current}) 가장 가까이 {closest:F1}m 다음 예고 포착={winding}";
