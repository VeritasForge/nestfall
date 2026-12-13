// 한 구역의 흐름: 플레이어를 시작 감지 상자 안으로 옮기면 입구가 닫히고 적이 나오는지, 화면 표시가 따르는지,
// 적을 모두 처치하면(웨이브 전부) 출구가 열리는지 확인한다. 첫 웨이브가 다 나온 순간 에디터를 멈춰 캡처할 수 있다.
using UnityEngine;
using Colony.Game;

var run = Object.FindAnyObjectByType<RunDirector>();
await Wait.Until(() => run.CurrentZone != null);
var zone = run.CurrentZone;
var p = Object.FindAnyObjectByType<Player>();
var hud = Object.FindAnyObjectByType<Hud>();
p.Body.Init(100000);
p.SetControlEnabled(false);
bool entryOpenAtStart = zone.EntryDoor.IsOpen;
var controller = p.GetComponent<CharacterController>();
controller.enabled = false;
p.transform.position = zone.Entry.position + new Vector3(0f, 0.1f, 5f);
controller.enabled = true;
await Wait.Until(() => zone.Encounter.Wave == 1, timeoutMs: 5000);
await Wait.Until(() => zone.Encounter.Alive >= 6, timeoutMs: 8000);
string firstWave = $"웨이브 {zone.Encounter.Wave}/{zone.Encounter.WaveCount}, 적 {zone.Encounter.Alive}, 표시 '{hud.WaveText}', 레이더 점 {hud.RadarDotCount}, 입구 닫힘={!zone.EntryDoor.IsOpen}";

float end = Time.time + 20f;
await Wait.Until(() =>
{
    foreach (var enemy in new System.Collections.Generic.List<Enemy>(zone.Encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(100000);
    return zone.Encounter.IsCleared || Time.time > end;
}, timeoutMs: 25000);
float wait = Time.time + 0.6f;
await Wait.Until(() => Time.time > wait);
return $"처음 입구 열림={entryOpenAtStart} | {firstWave} | 정리={zone.Encounter.IsCleared} 출구 열림={zone.ExitDoor.IsOpen}";
