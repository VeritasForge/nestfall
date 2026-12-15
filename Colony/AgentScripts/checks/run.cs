// 한 판 전체: 구역마다 플레이어를 시작 감지 상자로 옮겨 전투를 시작하고, 적을 모두 처치하며 9구역을 잇고, 둥지 중심의 보스를 쓰러뜨린다.
// 구역마다 모양, 화면 표시(구역 n / 9, 칸), 문 상태, 앞 구역 출구와 붙은 틈, 앞 구역이 사라졌는지를 기록하고,
// 보급품 카드가 뜨면 첫 카드를 고른다. 끝나면 엔딩이 뜨는지와 고른 강화 수를 확인한다. stopAtDepth를 3으로 바꾼 사본을 돌리면 세 번째 구역의 첫 웨이브에서 멈춰 캡처할 수 있다.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Colony.Game;

int stopAtDepth = 0;   // 0이면 끝까지
// 수송선 장면에서 시작했으면 강하정으로 판을 연다.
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
var hud = Object.FindAnyObjectByType<Hud>();
var supplies = Object.FindAnyObjectByType<SupplyScreen>();
p.Invulnerable = true;   // Body.Init으로 체력을 바꾸면 GameLoop의 전사 구독이 끊기므로 무적으로 다닌다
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
// 둥지 중심: 들어가 보스전을 시작하고, 보스 체력을 단계마다 깎으며(60% → 30%) 3초씩 지켜본 뒤 쓰러뜨린다.
var core = run.NextZone;
controller.enabled = false;
p.transform.position = core.Entry.position + new Vector3(0f, 0.1f, 4f);
controller.enabled = true;
await Wait.Until(() => run.InBossFight, timeoutMs: 5000);
var fight = core.GetComponent<BossFight>();
var bossBody = fight.Boss.GetComponent<Damageable>();
log.Append($"둥지 중심: {core.name.Replace("(Clone)", "")} 입구 닫힘={!core.EntryDoor.IsOpen} 보스 막대 '{hud.BossName}' {hud.BossFill:0.00} 구역 표시 숨김={!hud.ZoneVisible}\n");
foreach (float health in new[] { 0.6f, 0.3f })
{
    int target = Mathf.RoundToInt(bossBody.Health.Max * health);
    if (bossBody.Health.Current > target) bossBody.ApplyDamage(bossBody.Health.Current - target);
    float watch = Time.realtimeSinceStartup + 3f;
    await Wait.Until(() => Time.realtimeSinceStartup > watch, timeoutMs: 5000);
    log.Append($"  보스 체력 {health:P0}: 단계 {fight.Boss.Phase}, 막대 {hud.BossFill:0.00}, 불러낸 떼 {fight.SummonedAlive}, 구역의 적 {core.Encounter.Alive}\n");
}
bossBody.ApplyDamage(int.MaxValue);
await Wait.Until(() => run.IsComplete, timeoutMs: 5000);
log.Append($"  처치: 쓰러뜨림={fight.IsDefeated} 남은 적 {core.Encounter.Alive} 승리={run.Result?.Won} 샘플 {run.Samples}\n");
int upgrades = 0;
foreach (var pair in p.Stats.Owned) upgrades += pair.Value;
var ending = Object.FindAnyObjectByType<EndingScreen>();
await Wait.Until(() => ending.IsOpen, timeoutMs: 5000);
log.Append($"완료={run.IsComplete} 엔딩 {ending.PageCount}장 첫 장 '{ending.PageText.Split('\n')[0]}' 조작 꺼짐={!p.ControlEnabled} 고른 강화 {upgrades}개 무기 {p.Weapon.Slots.Count}칸");
return log.ToString();
