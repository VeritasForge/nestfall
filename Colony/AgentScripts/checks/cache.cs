// 무기 상자: 판의 계획대로 산탄총 상자가 놓인 구역까지 구역을 정리하며(보급품은 첫 카드) 가서,
// 상자가 계획한 무기 자리에 있는지, 레이더에 노란 점이 있는지, 닿으면 산탄총을 얻고 "산탄총 획득"이 뜨는지 확인한다.
// stopAtCache를 true로 바꾼 사본은 산탄총 구역에 들어가 상자 쪽을 바라본 채 멈춰 캡처할 수 있다.
using System.Collections.Generic;
using UnityEngine;
using Colony.Game;

bool stopAtCache = false;
var run = Object.FindAnyObjectByType<RunDirector>();
await Wait.Until(() => run.CurrentZone != null);
var supplies = Object.FindAnyObjectByType<SupplyScreen>();
var hud = Object.FindAnyObjectByType<Hud>();
var p = Object.FindAnyObjectByType<Player>();
p.Body.Init(1000000);
var controller = p.GetComponent<CharacterController>();
void Move(Vector3 position) { controller.enabled = false; p.transform.position = position; controller.enabled = true; }
int target = run.Plan.ShotgunDepth;
string log = $"산탄총 구역 {target}, 유탄 발사기 구역 {run.Plan.LauncherDepth}";

for (int depth = 1; depth < target; depth++)
{
    var zone = depth == 1 ? run.CurrentZone : run.NextZone;
    log += $" | 구역 {depth} 상자 {zone.GetComponentsInChildren<WeaponCache>().Length}";
    Move(zone.Entry.position + new Vector3(0f, 0.1f, 4f));
    await Wait.Until(() => run.CurrentZone == zone && zone.Encounter.Wave == 1, timeoutMs: 5000);
    float end = Time.realtimeSinceStartup + 90f;
    await Wait.Until(() =>
    {
        foreach (var enemy in new List<Enemy>(zone.Encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(1000000);
        return supplies.IsOpen || Time.realtimeSinceStartup > end;
    }, timeoutMs: 95000);
    supplies.Choose(0);
}

var cacheZone = run.NextZone;
var caches = cacheZone.GetComponentsInChildren<WeaponCache>();
var spot = cacheZone.WeaponSpots[run.Plan.WeaponSpotPick(target, cacheZone.WeaponSpots.Length)];
float gap = caches.Length > 0 ? Vector3.Distance(caches[0].transform.position, spot.position) : -1f;
await Wait.Until(() => hud.RadarMarkerCount == 1, timeoutMs: 3000);
log += $" | 구역 {target}({cacheZone.name.Replace("(Clone)", "")}) 상자 {caches.Length}, 무기 자리와 거리 {gap:0.00}m, 레이더 노란 점 {hud.RadarMarkerCount}";

if (stopAtCache)
{
    Move(cacheZone.Entry.position + new Vector3(0f, 0.1f, 4f));
    Vector3 look = caches[0].transform.position - p.transform.position;
    look.y = 0f;
    p.transform.rotation = Quaternion.LookRotation(look);
    await Wait.Until(() => cacheZone.Encounter.Wave == 1, timeoutMs: 5000);
    return log;
}

Move(caches[0].transform.position + new Vector3(0f, 0.1f, 0f));
float settle = Time.realtimeSinceStartup + 0.4f;
await Wait.Until(() => Time.realtimeSinceStartup > settle);
return log + $" | 주운 뒤: 무기 {p.Weapon.Slots.Count}칸, 지금 무기 '{p.Weapon.Current.Tuning.displayName}', 안내 '{(hud.NoticeVisible ? hud.NoticeText : "")}', 노란 점 {hud.RadarMarkerCount}, 상자 남음={caches[0] != null}";
