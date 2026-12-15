// 보스 혼자: 수송선 장면 먼 곳에 빈 방(40×40m)을 깔고 보스와 무적 플레이어(10m 앞)를 둔 뒤,
// 체력을 단계별로 깎으며(100% → 60% → 30%) 6초씩 무엇을 했는지 센다. 끝 화면은 3단계의 보스다(캡처용).
// 수송선 장면을 연 채로 돌린다.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEditor;
using Colony.Core;
using Colony.Game;

var message = Object.FindAnyObjectByType<MessageScreen>();
var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
for (int i = 0; i < 3 && message.IsOpen; i++) message.Close();   // 출동 안내, 조작법
await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);

var origin = new Vector3(500f, 0f, 500f);
var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
floor.name = "Boss Check Floor";
floor.transform.position = origin + new Vector3(0f, -0.5f, 0f);
floor.transform.localScale = new Vector3(40f, 1f, 40f);
Physics.SyncTransforms();
var surface = floor.AddComponent<NavMeshSurface>();
surface.collectObjects = CollectObjects.Children;
surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
surface.BuildNavMesh();

var p = Object.FindAnyObjectByType<Player>();
p.Invulnerable = true;
p.SetControlEnabled(false);
var controller = p.GetComponent<CharacterController>();
Vector3 bossAt = origin + new Vector3(0f, 0f, -6f);
Vector3 playerAt = origin + new Vector3(0f, 0.1f, 4f);
controller.enabled = false;
p.transform.SetPositionAndRotation(playerAt, Quaternion.LookRotation(bossAt - playerAt));
controller.enabled = true;

var tuning = AssetDatabase.LoadAssetAtPath<BossTuning>("Assets/Game/Tuning/Boss.asset");
var boss = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Boss.prefab"), bossAt, Quaternion.identity)
    .GetComponent<EnemyBoss>();
boss.Init(tuning, p.Body);
int summoned = 0;
boss.SummonRequested += count => summoned += count;
var body = boss.GetComponent<Damageable>();
var log = new StringBuilder();

foreach (float health in new[] { 1f, 0.6f, 0.3f })
{
    int target = Mathf.RoundToInt(tuning.maxHealth * health);
    if (body.Health.Current > target) body.ApplyDamage(body.Health.Current - target);
    var starts = new Dictionary<BossAction, int>();
    BossAction last = BossAction.Approach;
    int summonedBefore = summoned;
    float end = Time.realtimeSinceStartup + 6f;
    await Wait.Until(() =>
    {
        if (boss.Action != last)
        {
            last = boss.Action;
            starts[last] = starts.TryGetValue(last, out int n) ? n + 1 : 1;
        }
        return Time.realtimeSinceStartup > end;
    }, timeoutMs: 8000, pollMs: 16);
    var parts = new List<string>();
    foreach (var pair in starts) parts.Add($"{pair.Key} {pair.Value}");
    log.Append($"체력 {health:P0} → 단계 {boss.Phase}, 속도 {boss.MoveSpeed:0.0}, 불러내기 {summoned - summonedBefore}마리: {string.Join(", ", parts)}\n");
}
return log.ToString();
