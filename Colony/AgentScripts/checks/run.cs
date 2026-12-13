// 한 판 전체: 구역마다 플레이어를 시작 감지 상자로 옮겨 전투를 시작하고, 적을 모두 처치하며 9구역을 잇는다.
// 구역마다 모양, 화면 표시(구역 n / 9, 칸), 문 상태, 앞 구역 출구와 붙은 틈, 앞 구역이 사라졌는지를 기록하고,
// 보급품 카드가 뜨면 첫 카드를 고른다. 끝나면 결과 문구와 고른 강화 수를 확인한다. stopAtDepth를 3으로 바꾼 사본을 돌리면 세 번째 구역의 첫 웨이브에서 멈춰 캡처할 수 있다.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Colony.Game;

int stopAtDepth = 0;   // 0이면 끝까지
var run = Object.FindAnyObjectByType<RunDirector>();
await Wait.Until(() => run.CurrentZone != null);
var p = Object.FindAnyObjectByType<Player>();
var hud = Object.FindAnyObjectByType<Hud>();
var supplies = Object.FindAnyObjectByType<SupplyScreen>();
p.Body.Init(1000000);
p.SetControlEnabled(false);
var controller = p.GetComponent<CharacterController>();
var log = new StringBuilder();
log.Append($"순서 [{string.Join(",", run.Plan.ZoneOrder)}] 첫 입구 닫힘={!run.CurrentZone.EntryDoor.IsOpen} '{hud.ZoneText}'\n");

ZoneLayout previous = null;
for (int depth = 1; depth <= run.Plan.ZoneOrder.Count; depth++)
{
    var zone = depth == 1 ? run.CurrentZone : run.NextZone;
    string gap = previous == null ? "" : $" 틈 {Vector3.Distance(zone.Entry.position, previous.Exit.position):0.00}m";
    controller.enabled = false;
    p.transform.position = zone.Entry.position + new Vector3(0f, 0.1f, 4f);
    controller.enabled = true;
    await Wait.Until(() => run.CurrentZone == zone && zone.Encounter.Wave == 1, timeoutMs: 5000);
    if (depth == stopAtDepth)
    {
        await Wait.Until(() => zone.Encounter.Alive >= 6, timeoutMs: 8000);
        return log.Append($"구역 {depth}에서 멈춤: '{hud.ZoneText}' 칸 {hud.ZonePipsLit}/{hud.ZonePipCount} '{hud.WaveText}' 적 {zone.Encounter.Alive}").ToString();
    }
    float end = Time.realtimeSinceStartup + 90f;
    await Wait.Until(() =>
    {
        foreach (var enemy in new List<Enemy>(zone.Encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(1000000);
        return zone.Encounter.IsCleared || Time.realtimeSinceStartup > end;
    }, timeoutMs: 95000);
    bool offered = supplies.IsOpen;
    if (offered) supplies.Choose(0);
    float settle = Time.realtimeSinceStartup + 0.6f;
    await Wait.Until(() => Time.realtimeSinceStartup > settle);
    string previousGone = depth == 1 ? "-" : (previous == null).ToString();   // 파괴된 구역은 Unity의 null 비교로 null이다
    log.Append($"구역 {depth}: {zone.name.Replace("(Clone)", "")} '{hud.ZoneText}' 칸 {hud.ZonePipsLit}/{hud.ZonePipCount} 웨이브 {zone.Encounter.WaveCount} 정리={zone.Encounter.IsCleared} 입구 닫힘={!zone.EntryDoor.IsOpen} 카드={offered} 출구 열림={zone.ExitDoor.IsOpen}{gap} 앞 구역 사라짐={previousGone}\n");
    previous = zone;
}
int upgrades = 0;
foreach (var pair in p.Stats.Owned) upgrades += pair.Value;
log.Append($"완료={run.IsComplete} 결과 보임={hud.RunCompleteVisible} '{hud.RunCompleteText}' 조작 꺼짐={!p.ControlEnabled} 고른 강화 {upgrades}개 무기 {p.Weapon.Slots.Count}칸");
return log.ToString();
