// 가장 가까운 적을 조준해 쏘면서, 맞은 순간 흰색으로 번쩍이는지, 뒤로 밀리는지, 죽을 때 조각으로 흩어지는지 확인한다.
// 밀려난 거리만 재기 위해 적의 이동을 멈춰 둔다. 맞은 순간의 값은 효과 부품들 다음에 실행되는 알림에서 읽는다.
using UnityEngine;
using UnityEngine.AI;
using Colony.Game;

var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var waves = Object.FindAnyObjectByType<WaveSpawner>();
float end = Time.time + 2f;
await Wait.Until(() => waves.Alive >= 1 || Time.time > end);
waves.enabled = false;
var all = Object.FindObjectsByType<EnemyCharger>(FindObjectsSortMode.None);
for (int i = 1; i < all.Length; i++) Object.Destroy(all[i].gameObject);
var enemy = all[0];
var agent = enemy.GetComponent<NavMeshAgent>();
agent.isStopped = true;
var visual = enemy.GetComponentInChildren<Renderer>();
var skin = visual.sharedMaterial;
var pivot = p.GetComponentInChildren<Camera>().transform.parent;

float Distance() { Vector3 d = enemy.transform.position - p.transform.position; d.y = 0f; return d.magnitude; }
float startDistance = Distance();
int hits = 0, flashedHits = 0, debrisPieces = 0;
float lastDistance = startDistance;
string pushes = "";
var body = enemy.GetComponent<Damageable>();
body.Damaged += _ =>
{
    hits++;
    if (visual.sharedMaterial != skin) flashedHits++;
    float now = Distance();
    pushes += " " + (now - lastDistance).ToString("F2");
    lastDistance = now;
};
p.Weapon.SetFireHeld(true);
end = Time.time + 3f;
await Wait.Until(() =>
{
    if (enemy == null)
    {
        var burst = Object.FindAnyObjectByType<DebrisBurst>();
        if (burst != null) debrisPieces = burst.PieceCount;
        return true;
    }
    Vector3 aim = enemy.transform.position + Vector3.up * 0.5f;
    Vector3 flat = aim - p.transform.position; flat.y = 0f;
    p.transform.rotation = Quaternion.LookRotation(flat);
    pivot.rotation = Quaternion.LookRotation(aim - pivot.position);
    return Time.time > end;
});
p.Weapon.SetFireHeld(false);
return "맞은 횟수=" + hits + " 맞은 순간 흰색=" + flashedHits + " 맞을 때마다 멀어진 거리(m)=" + pushes
     + " 처치=" + (enemy == null) + " 흩어진 조각=" + debrisPieces;
