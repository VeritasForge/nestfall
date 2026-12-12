// 적 20마리가 한가운데의 허수아비를 향해 몰려드는 동안 초당 화면 수를 잰다.
// 화면 주사율 맞춤(vSync)을 켠 상태와 끈 상태(여유 확인용)를 각각 5초씩 잰다.
using UnityEngine;
using UnityEditor;
using Colony.Game;

Object.FindAnyObjectByType<WaveSpawner>().enabled = false;
var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var dummy = new GameObject("Dummy").AddComponent<Damageable>();
dummy.transform.position = new Vector3(0f, 0f, 3f);
dummy.Init(1000000);
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Charger.prefab");
var tuning = AssetDatabase.LoadAssetAtPath<EnemyTuning>("Assets/Game/Tuning/Charger.asset");
var corners = new[] { new Vector3(13f, 0f, 8.5f), new Vector3(-13f, 0f, 8.5f), new Vector3(13f, 0f, -8.5f), new Vector3(-13f, 0f, -8.5f) };
for (int i = 0; i < 20; i++)
{
    var e = Object.Instantiate(prefab, corners[i % 4] + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)), Quaternion.identity);
    e.GetComponent<EnemyCharger>().Init(tuning, dummy);
}
float wait = Time.realtimeSinceStartup + 1f;
await Wait.Until(() => Time.realtimeSinceStartup > wait);

int alive = Object.FindObjectsByType<EnemyCharger>(FindObjectsSortMode.None).Length;
// 설정을 바꾸지 않은 채 5초 동안, 프레임 길이를 구간별로 센다. 화면 주사율 맞춤은 에디터 Game 창에서 무시된다.
int f0 = Time.frameCount, over20 = 0, over50 = 0;
float t0 = Time.realtimeSinceStartup, worst = 0f, end = t0 + 5f;
int lastFrame = Time.frameCount;
await Wait.Until(() =>
{
    if (Time.frameCount != lastFrame)
    {
        lastFrame = Time.frameCount;
        float dt = Time.unscaledDeltaTime;
        worst = Mathf.Max(worst, dt);
        if (dt > 0.020f) over20++;
        if (dt > 0.050f) over50++;
    }
    return Time.realtimeSinceStartup > end;
}, timeoutMs: 15000, pollMs: 1);
float fps = (Time.frameCount - f0) / (Time.realtimeSinceStartup - t0);
return "적 " + alive + "마리, 화면 " + Screen.width + "x" + Screen.height + " | 평균 " + fps.ToString("F0") + "장/초, 20ms 넘는 프레임 "
     + over20 + "개, 50ms 넘는 프레임 " + over50 + "개, 가장 긴 프레임 " + (worst * 1000f).ToString("F1") + "ms";
