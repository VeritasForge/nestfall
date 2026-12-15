// 자동 조작으로 한 판(9구역과 둥지 중심의 보스)을 끝까지 해 본다(1단계 soak-bot을 넓힌 것). 실제 수치·실제 적·실제 무기로 싸운다.
// 수송선 장면에서 시작했으면 강하정으로 판을 연다.
//   싸울 때: 가장 가까운 보이는 적을 조준해 쏘고, 옆으로 움직이며, 가까우면 물러나고 붙으면 대시한다.
//            사람처럼: 조준은 초당 300도까지만 돌리고, 새 적을 잡으면 0.25초 뒤에 쏘며, 조준이 3도 안일 때만 쏜다.
//            보이는 적이 없으면 가장 가까운 적에게 길을 따라 다가간다. 지금 무기의 탄이 다 떨어지면 탄이 있는 무기로 바꾸고,
//            모든 무기가 비면 근접 타격.
//   적이 없을 때(웨이브 사이): 재장전하고, 무기 상자와 탄약 상자를 주우러 간다.
//   정리하면 보급품 카드를 시드로 섞어 하나 고르고, 남은 무기 상자를 주운 뒤 다음 구역으로 순간 이동한다.
//   순간 이동 대신 걸었다면 든 시간(출구까지의 길 + 통로)을 따로 더해 적는다.
// 구역마다 게임 시간, 남은 체력, 탄약, 처치 수, 고른 카드를 적고, 전사하면 멈춘다.
// 오래 걸리므로 playcheck.sh의 대기 시간을 넉넉히(1500초) 주고 뒤에서 돌린다.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
if (ship != null)
{
    await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
    var first = Object.FindAnyObjectByType<MessageScreen>();
    for (int i = 0; i < 3 && first.IsOpen; i++) first.Close();   // 출동 안내, 조작법
    await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);
    foreach (var terminal in Object.FindObjectsByType<Terminal>(FindObjectsSortMode.None))
        if (terminal.Prompt == "강하") terminal.Use();
}
RunDirector run = null;
await Wait.Until(() => (run = Object.FindAnyObjectByType<RunDirector>()) != null && run.CurrentZone != null, timeoutMs: 15000);
var p = Object.FindAnyObjectByType<Player>();
var loop = Object.FindAnyObjectByType<GameLoop>();
var supplies = Object.FindAnyObjectByType<SupplyScreen>();
loop.RestartAction = () => { };                 // 전사해도 장면을 다시 불러오지 않는다(기록을 남기려고)
p.SetControlEnabled(false);
var controller = p.GetComponent<CharacterController>();
var pivot = p.GetComponentInChildren<Camera>().transform.parent;
var eye = p.GetComponentInChildren<Camera>().transform;
int sightMask = ~(1 << LayerMask.NameToLayer("Player"));
var random = new System.Random(run.Plan.Seed);
int kills = 0;
p.Weapon.HitTarget += (target, killed) => { if (killed) kills++; };

void Move(Vector3 position) { controller.enabled = false; p.transform.position = position; controller.enabled = true; }

Vector3 Chest(Component thing)
{
    var collider = thing.GetComponentInChildren<Collider>();
    return collider != null ? collider.bounds.center : thing.transform.position + Vector3.up * 0.8f;
}

bool Visible(Enemy enemy)
{
    Vector3 to = Chest(enemy) - eye.position;
    if (!Physics.Raycast(eye.position, to.normalized, out RaycastHit hit, to.magnitude + 0.5f, sightMask, QueryTriggerInteraction.Ignore))
        return true;
    return hit.collider.GetComponentInParent<Enemy>() == enemy;
}

const float TurnDegreesPerSecond = 300f;
const float ReactionSeconds = 0.25f;
const float FireConeDegrees = 3f;
float lastTick = Time.time;

// 조준을 point 쪽으로 이번 틱에 돌릴 수 있는 만큼만 돌리고, 남은 각도를 돌려준다.
float AimToward(Vector3 point)
{
    float dt = Mathf.Max(0f, Time.time - lastTick);
    float step = TurnDegreesPerSecond * dt;
    Vector3 flat = point - p.transform.position;
    flat.y = 0f;
    if (flat.sqrMagnitude > 0.001f)
        p.transform.rotation = Quaternion.RotateTowards(p.transform.rotation, Quaternion.LookRotation(flat), step);
    Vector3 look = point - pivot.position;
    float wantPitch = -Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg;
    float pitch = pivot.localEulerAngles.x;
    if (pitch > 180f) pitch -= 360f;
    pivot.localRotation = Quaternion.Euler(Mathf.MoveTowards(pitch, wantPitch, step), 0f, 0f);
    return Vector3.Angle(eye.forward, point - eye.position);
}

Enemy lastTarget = null;
float acquiredAt = 0f;

var path = new NavMeshPath();
float nextPath = 0f;
Vector3 corner = Vector3.zero;
void WalkTo(Vector3 goal)
{
    if (Time.time >= nextPath)
    {
        nextPath = Time.time + 0.25f;
        corner = goal;
        if (NavMesh.SamplePosition(p.transform.position, out NavMeshHit from, 2f, NavMesh.AllAreas)
            && NavMesh.SamplePosition(goal, out NavMeshHit to, 2f, NavMesh.AllAreas)
            && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) && path.corners.Length > 1)
            corner = path.corners[1];
    }
    Vector3 flat = corner - p.transform.position;
    flat.y = 0f;
    if (flat.sqrMagnitude > 0.01f) p.transform.rotation = Quaternion.LookRotation(flat);
    pivot.localRotation = Quaternion.identity;
    p.Motor.SetMoveInput(new Vector2(0f, 1f));
}

float PathLength(Vector3 from, Vector3 to)
{
    if (!NavMesh.SamplePosition(from, out NavMeshHit a, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out NavMeshHit b, 2f, NavMesh.AllAreas)) return 0f;
    if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)) return 0f;
    float length = 0f;
    for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
    return length;
}

bool HasAmmo(WeaponSlot slot) => slot.Ammo.Loaded > 0 || slot.Ammo.Reserve > 0;

// 지금 무기가 비면 탄이 있는 무기로 바꾼다. 모두 비었으면 false.
bool ReadyWeapon()
{
    if (HasAmmo(p.Weapon.Current)) return true;
    for (int i = 0; i < p.Weapon.Slots.Count; i++)
        if (HasAmmo(p.Weapon.Slots[i])) { p.Weapon.Equip(i); return true; }
    return false;
}

Transform Loot(ZoneLayout zone)
{
    Transform best = null;
    float bestDistance = float.MaxValue;
    foreach (var cache in zone.GetComponentsInChildren<WeaponCache>())
    {
        float d = Vector3.Distance(cache.transform.position, p.transform.position);
        if (d < bestDistance) { bestDistance = d; best = cache.transform; }
    }
    if (best != null) return best;
    bool wantAmmo = false;
    foreach (var slot in p.Weapon.Slots) if (slot.Ammo.Reserve < slot.Ammo.ReserveMax / 2) wantAmmo = true;
    if (!wantAmmo) return null;
    foreach (var pickup in zone.GetComponentsInChildren<AmmoPickup>())
    {
        float d = Vector3.Distance(pickup.transform.position, p.transform.position);
        if (d < bestDistance) { bestDistance = d; best = pickup.transform; }
    }
    return best;
}

string Ammo()
{
    var parts = new List<string>();
    foreach (var slot in p.Weapon.Slots) parts.Add($"{slot.Tuning.displayName} {slot.Ammo.Loaded}/{slot.Ammo.Reserve}");
    return string.Join(", ", parts);
}

var log = new StringBuilder();
float runStart = Time.time;
float walking = 0f;
float strafe = 1f, strafeFlip = 0f;
ZoneLayout previous = null;
int nestCoreDepth = run.Plan.ZoneOrder.Count + 1;
for (int depth = 1; depth <= nestCoreDepth && !loop.IsOver; depth++)
{
    var zone = depth == 1 ? run.CurrentZone : run.NextZone;
    if (previous != null)
    {
        Vector3 exitInside = previous.ExitDoor.transform.position + new Vector3(0f, 0f, -1.5f);
        walking += (PathLength(p.transform.position, exitInside) + 1.5f + 6f + 4f) / p.Motor.MoveSpeed;
    }
    Move(zone.Entry.position + new Vector3(0f, 0.1f, 4f));
    float zoneStart = Time.time;
    lastTick = Time.time;
    int killsAtStart = kills;
    await Wait.Until(() =>
    {
        if (loop.IsOver || supplies.IsOpen || zone.Encounter.IsCleared) return true;
        if (p.ControlEnabled) p.SetControlEnabled(false);
        if (Time.time > strafeFlip) { strafe = -strafe; strafeFlip = Time.time + 1.5f; }
        Enemy target = null, nearest = null;
        float best = float.MaxValue, bestAny = float.MaxValue;
        foreach (var enemy in zone.Encounter.Enemies)
        {
            if (enemy == null) continue;
            float d = Vector3.Distance(enemy.transform.position, p.transform.position);
            if (d < bestAny) { bestAny = d; nearest = enemy; }
            if (d < best && Visible(enemy)) { best = d; target = enemy; }
        }
        bool armed = ReadyWeapon();
        if (target != lastTarget) { lastTarget = target; acquiredAt = Time.time; }
        if (target != null)
        {
            float off = AimToward(Chest(target));
            p.Motor.SetMoveInput(new Vector2(strafe, best < 5f ? -1f : 0f));
            if (best < 2.5f) p.Motor.RequestDash();
            p.Weapon.SetFireHeld(armed && Time.time - acquiredAt >= ReactionSeconds && off < FireConeDegrees);
            if (!armed && best < 2.4f) p.Weapon.RequestMelee();
        }
        else if (nearest != null)
        {
            p.Weapon.SetFireHeld(false);
            WalkTo(nearest.transform.position);
        }
        else
        {
            p.Weapon.SetFireHeld(false);
            if (p.Weapon.Ammo.Loaded < p.Weapon.Ammo.MagazineSize) p.Weapon.RequestReload();
            var loot = Loot(zone);
            if (loot != null) WalkTo(loot.position);
            else p.Motor.SetMoveInput(Vector2.zero);
        }
        lastTick = Time.time;
        return false;
    }, timeoutMs: 600000, pollMs: 16);
    p.Weapon.SetFireHeld(false);
    p.Motor.SetMoveInput(Vector2.zero);
    if (loop.IsOver)
    {
        string where = depth == nestCoreDepth ? "둥지 중심" : $"구역 {depth} {zone.name.Replace("(Clone)", "")}";
        log.Append($"{where}: {Time.time - zoneStart:0}초 만에 전사, 처치 {kills - killsAtStart}, {Ammo()}\n");
        break;
    }
    float fight = Time.time - zoneStart;
    if (depth == nestCoreDepth)
    {
        log.Append($"둥지 중심: 보스전 {fight:0}초, 체력 {p.Body.Health.Current}/{p.Body.Health.Max}, 처치 {kills - killsAtStart}, {Ammo()}\n");
        break;
    }
    string card = "-";
    if (supplies.IsOpen)
    {
        int pick = random.Next(supplies.OptionCount);
        card = supplies.OptionTitle(pick);
        supplies.Choose(pick);
    }
    // 남은 무기 상자를 주우러 간다(최대 10초)
    float lootEnd = Time.time + 10f;
    await Wait.Until(() =>
    {
        if (p.ControlEnabled) p.SetControlEnabled(false);
        Transform cache = null;
        foreach (var c in zone.GetComponentsInChildren<WeaponCache>()) cache = c.transform;
        if (cache == null || Time.time > lootEnd) return true;
        WalkTo(cache.position);
        return false;
    }, timeoutMs: 15000, pollMs: 16);
    p.Motor.SetMoveInput(Vector2.zero);
    log.Append($"구역 {depth} {zone.name.Replace("(Clone)", "")}: 전투 {fight:0}초, 체력 {p.Body.Health.Current}/{p.Body.Health.Max}, 처치 {kills - killsAtStart}, {Ammo()}, 카드 {card}\n");
    previous = zone;
}

float gameTime = Time.time - runStart;
string result = run.IsComplete ? "완료" : (loop.IsOver ? "전사" : "중단");
return log.Append($"{result}: 게임 시간 {gameTime / 60f:0.0}분(판 기록 {run.Elapsed / 60f:0.0}분) + 걸었다면 {walking / 60f:0.0}분 = {(gameTime + walking) / 60f:0.0}분, 처치 {kills}").ToString();
