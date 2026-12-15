// 기록 조각 한 바퀴: 수송선에서 강하해, 기록이 놓인 구역까지 적을 정리하며 나아가 기록을 줍고, 전사해 수송선으로 돌아와
// 기록 단말기를 연다. 수송선 장면을 연 채로 돌린다. 끝난 화면은 기록 화면이다(캡처용).
using System.Collections.Generic;
using UnityEngine;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var first = Object.FindAnyObjectByType<MessageScreen>();
for (int i = 0; i < 3 && first.IsOpen; i++) first.Close();   // 출동 안내, 조작법
await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);
foreach (var terminal in Object.FindObjectsByType<Terminal>(FindObjectsSortMode.None))
    if (terminal.Prompt == "강하") terminal.Use();

RunDirector run = null;
await Wait.Until(() => (run = Object.FindAnyObjectByType<RunDirector>()) != null && run.CurrentZone != null, timeoutMs: 15000);
var p = Object.FindAnyObjectByType<Player>();
var hud = Object.FindAnyObjectByType<Hud>();
var supplies = Object.FindAnyObjectByType<SupplyScreen>();
var controller = p.GetComponent<CharacterController>();
p.Invulnerable = true;   // Body.Init으로 체력을 바꾸면 GameLoop의 전사 구독이 끊기므로 무적으로 다닌다
void Move(Vector3 position) { controller.enabled = false; p.transform.position = position; controller.enabled = true; }

string notice = "";
int depthFound = 0;
for (int depth = 1; depth <= 9 && depthFound == 0; depth++)
{
    var zone = depth == 1 ? run.CurrentZone : run.NextZone;
    Move(zone.Entry.position + new Vector3(0f, 0.1f, 4f));
    await Wait.Until(() => run.CurrentZone == zone && zone.Encounter.Wave == 1, timeoutMs: 5000);
    var records = zone.GetComponentsInChildren<RecordPickup>();
    if (records.Length > 0)
    {
        Move(records[0].transform.position + Vector3.up * 0.1f);
        await Wait.Until(() => records[0] == null, timeoutMs: 3000);
        notice = hud.NoticeText;
        depthFound = depth;
        break;
    }
    float end = Time.realtimeSinceStartup + 90f;
    await Wait.Until(() =>
    {
        foreach (var enemy in new List<Enemy>(zone.Encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(1000000);
        return zone.Encounter.IsCleared || Time.realtimeSinceStartup > end;
    }, timeoutMs: 95000);
    await Wait.Until(() => supplies.IsOpen || zone.ExitDoor.IsOpen, timeoutMs: 3000);
    if (supplies.IsOpen) supplies.Choose(0);
}
p.Invulnerable = false;
p.Body.ApplyDamage(int.MaxValue);

ShipDirector back = null;
await Wait.Until(() => (back = Object.FindAnyObjectByType<ShipDirector>()) != null && back.Progress != null, timeoutMs: 15000);
var wake = Object.FindAnyObjectByType<MessageScreen>();
await Wait.Until(() => wake.IsOpen, timeoutMs: 3000);
string wakeBody = wake.BodyText.Replace("\n", " | ");
wake.Close();
await Wait.Until(() => !back.ScreenOpen, timeoutMs: 2000);
foreach (var terminal in Object.FindObjectsByType<Terminal>(FindObjectsSortMode.None))
    if (terminal.Prompt == "기록 읽기") terminal.Use();
var screen = Object.FindAnyObjectByType<RecordsScreen>();
await Wait.Until(() => screen.IsOpen, timeoutMs: 2000);
return $"구역 {depthFound}에서 '{notice}'\n깨어남: {wakeBody}\n기록 화면: {screen.RowText(0)} / {screen.RowText(1)} / 본문 {screen.BodyText.Length}자";
