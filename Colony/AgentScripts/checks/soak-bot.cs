// 자동 조작으로 최대 60초 싸워 본다: 가장 가까운 적을 조준해 쏘고, 옆으로 움직이고, 붙으면 대시로 피하고,
// 탄약이 없으면 근접 타격, 적이 없으면 가까운 탄약을 주우러 간다. 10초마다 상태를 적고, 전사하면 멈춘다.
using UnityEngine;
using Colony.Game;

var p = Object.FindAnyObjectByType<Player>();
var waves = Object.FindAnyObjectByType<WaveSpawner>();
var loop = Object.FindAnyObjectByType<GameLoop>();
p.SetControlEnabled(false);
var pivot = p.GetComponentInChildren<Camera>().transform.parent;
int kills = 0, shots = 0, ammoPicked = 0, lastReserve = p.Weapon.Ammo.Reserve;
p.Weapon.HitTarget += (t, killed) => { if (killed) kills++; };
p.Weapon.Fired += () => shots++;
float start = Time.time, nextLog = start, strafeFlip = start;
float strafe = 1f;
string log = "";
await Wait.Until(() =>
{
    if (loop.IsOver) return true;
    var ammo = p.Weapon.Ammo;
    if (ammo.Reserve > lastReserve && !p.Weapon.IsReloading) ammoPicked += ammo.Reserve - lastReserve;
    lastReserve = ammo.Reserve;
    if (Time.time >= nextLog)
    {
        log += string.Format(" [{0:F0}s 웨이브{1} 적{2} 체력{3} 탄{4}/{5}]", Time.time - start, waves.Wave, waves.Alive,
            p.Body.Health.Current, ammo.Loaded, ammo.Reserve);
        nextLog += 10f;
    }
    if (Time.time > strafeFlip) { strafe = -strafe; strafeFlip = Time.time + 1.5f; }

    EnemyCharger nearest = null;
    float best = float.MaxValue;
    foreach (var e in Object.FindObjectsByType<EnemyCharger>(FindObjectsSortMode.None))
    {
        float d = Vector3.Distance(e.transform.position, p.transform.position);
        if (d < best) { best = d; nearest = e; }
    }
    if (nearest == null)
    {
        p.Weapon.SetFireHeld(false);
        var pickup = Object.FindAnyObjectByType<AmmoPickup>();
        if (pickup == null) { p.Motor.SetMoveInput(Vector2.zero); return Time.time - start > 60f; }
        Vector3 to = pickup.transform.position - p.transform.position; to.y = 0f;
        p.transform.rotation = Quaternion.LookRotation(to);
        p.Motor.SetMoveInput(new Vector2(0f, 1f));
        return Time.time - start > 60f;
    }
    Vector3 aim = nearest.transform.position + Vector3.up * 0.5f;
    Vector3 flat = aim - p.transform.position; flat.y = 0f;
    p.transform.rotation = Quaternion.LookRotation(flat);
    pivot.rotation = Quaternion.LookRotation(aim - pivot.position);
    p.Motor.SetMoveInput(new Vector2(strafe, best < 4f ? -1f : 0f));
    if (best < 2.5f) p.Motor.RequestDash();
    bool empty = ammo.Loaded == 0 && ammo.Reserve == 0;
    p.Weapon.SetFireHeld(!empty);
    if (empty && best < 2.2f) p.Weapon.RequestMelee();
    return Time.time - start > 60f;
}, timeoutMs: 75000, pollMs: 16);
p.Weapon.SetFireHeld(false);
p.Motor.SetMoveInput(Vector2.zero);
return "버틴 시간=" + (Time.time - start).ToString("F0") + "s 전사=" + loop.IsOver + " 웨이브=" + waves.Wave + " 처치=" + kills
     + " 발사=" + shots + " 주운 탄약=" + ammoPicked + " 탄=" + p.Weapon.Ammo.Loaded + "/" + p.Weapon.Ammo.Reserve + " 체력=" + p.Body.Health.Current
     + "\n" + log;
