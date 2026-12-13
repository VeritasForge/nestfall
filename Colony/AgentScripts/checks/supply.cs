// 보급품: 첫 구역을 정리하면 게임이 멈추고 카드 3장이 뜨는지, 두 번째 카드를 고르면 강화가 적용되고 출구가 열리는지.
// (1·2·3 키로 고르는 것은 자동 검사 SupplyScreenTests가 가짜 키보드로 확인한다. 여기서는 Choose를 직접 부른다.)
// stopOnCards를 true로 바꾼 사본을 돌리면 카드가 뜬 채로 멈춰 캡처할 수 있다.
using System.Collections.Generic;
using UnityEngine;
using Colony.Core;
using Colony.Game;

bool stopOnCards = false;
var run = Object.FindAnyObjectByType<RunDirector>();
await Wait.Until(() => run.CurrentZone != null);
var zone = run.CurrentZone;
var supplies = Object.FindAnyObjectByType<SupplyScreen>();
var p = Object.FindAnyObjectByType<Player>();
p.Body.Init(1000000);
var controller = p.GetComponent<CharacterController>();
controller.enabled = false;
p.transform.position = zone.Entry.position + new Vector3(0f, 0.1f, 4f);
controller.enabled = true;
await Wait.Until(() => zone.Encounter.Wave == 1, timeoutMs: 5000);
float end = Time.realtimeSinceStartup + 60f;
await Wait.Until(() =>
{
    foreach (var enemy in new List<Enemy>(zone.Encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(1000000);
    return supplies.IsOpen || Time.realtimeSinceStartup > end;
}, timeoutMs: 65000);
var titles = new List<string>();
for (int i = 0; i < supplies.OptionCount; i++) titles.Add(supplies.OptionTitle(i));
string shown = $"카드 [{string.Join(", ", titles)}] 시간 배율 {Time.timeScale} 출구 열림={zone.ExitDoor.IsOpen} 조작={p.ControlEnabled} 마우스 잠김={Cursor.lockState == CursorLockMode.Locked}";
if (stopOnCards) return shown;

UpgradeDef pick = null;
foreach (var upgrade in UpgradeCatalog.All) if (upgrade.Title == titles[1]) pick = upgrade;
supplies.Choose(1);
float settle = Time.realtimeSinceStartup + 0.6f;
await Wait.Until(() => Time.realtimeSinceStartup > settle);
return shown + $" | '{pick.Title}' 고름 → 중첩 {p.Stats.Count(pick.Id)}, 화면 닫힘={!supplies.IsOpen}, 시간 배율 {Time.timeScale}, 출구 열림={zone.ExitDoor.IsOpen}, 조작={p.ControlEnabled}, 다음 구역 붙음={run.NextZone != null}";
