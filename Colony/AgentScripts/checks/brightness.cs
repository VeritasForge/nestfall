// 화면 밝기 캡처용(판 장면을 연 채로 돌린다): 첫 구역에 들어가 적이 나온 뒤, 아래 PERCENT의 밝기를 화면에만 넣고
// (설정 파일에는 쓰지 않는다) 시간을 거의 멈춘다. playcheck.sh에 캡처 파일을 주어 찍는다.
// 다른 밝기는 PERCENT 줄의 값을 바꾼 사본으로 돌린다. 분위기를 보려면 DEPTH_KIND 줄의 분위기를 바꾼다.
using System.Collections.Generic;
using UnityEngine;
using Colony.Game;

float percent = 0.5f; //PERCENT
RunDirector run = null;
await Wait.Until(() => (run = Object.FindAnyObjectByType<RunDirector>()) != null && run.CurrentZone != null, timeoutMs: 15000);
var player = Object.FindAnyObjectByType<Player>();
player.Invulnerable = true;
var zone = run.CurrentZone;
var controller = player.GetComponent<CharacterController>();
controller.enabled = false;
player.transform.position = zone.Entry.position + new Vector3(0f, 0.1f, 4f);
controller.enabled = true;
await Wait.Until(() => zone.Encounter.Wave == 1 && zone.Encounter.Enemies.Count >= 4, timeoutMs: 8000);
float until = Time.realtimeSinceStartup + 1.2f;
await Wait.Until(() => Time.realtimeSinceStartup > until, timeoutMs: 3000);
Enemy nearest = null;
foreach (var enemy in new List<Enemy>(zone.Encounter.Enemies))
    if (nearest == null || (enemy.transform.position - player.transform.position).sqrMagnitude < (nearest.transform.position - player.transform.position).sqrMagnitude) nearest = enemy;
Vector3 to = nearest.transform.position - player.transform.position;
player.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 0f);
ScreenBrightness.Apply(GameSettings.ExposureFor(percent));
Time.timeScale = 0.02f;
return $"brightness {percent:0.00} → exposure {ScreenBrightness.Exposure:0.00}, enemies {zone.Encounter.Enemies.Count}, nearest {to.magnitude:0.0}m";
