// 적이 다가와 때리는지, 방 밖으로 떨어지면 전사 처리되고 2초 뒤 장면이 한 번 다시 시작되는지 확인한다.
using UnityEngine;
using UnityEditor;
using Colony.Game;

var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Charger.prefab");
var tuning = AssetDatabase.LoadAssetAtPath<EnemyTuning>("Assets/Game/Tuning/Charger.asset");
var enemy = Object.Instantiate(prefab, new Vector3(12f, 0f, 8f), Quaternion.identity).GetComponent<EnemyCharger>();
enemy.Init(tuning, p.Body);
float startDistance = Vector3.Distance(enemy.transform.position, p.transform.position);

float end = Time.time + 6f;
await Wait.Until(() => p.Body.Health.Current < 100 || Time.time > end);
float arrivedDistance = Vector3.Distance(enemy.transform.position, p.transform.position);
int healthAfterFirstHit = p.Body.Health.Current;
end = Time.time + 1.7f;
await Wait.Until(() => Time.time > end);
int healthLater = p.Body.Health.Current;

// 방 밖 아래로 떨어뜨린다
var loop = Object.FindAnyObjectByType<GameLoop>();
var controller = p.GetComponent<CharacterController>();
controller.enabled = false;
p.transform.position = new Vector3(0f, -11f, 0f);
controller.enabled = true;
end = Time.time + 1f;
await Wait.Until(() => loop.IsOver || Time.time > end);
bool over = loop.IsOver;
bool controlOff = !p.ControlEnabled;

end = Time.time + 2.6f;
await Wait.Until(() => Time.time > end);
var newLoop = Object.FindAnyObjectByType<GameLoop>();
var newPlayer = Object.FindAnyObjectByType<Player>();
return "처음 거리=" + startDistance.ToString("F1") + " 도착 거리=" + arrivedDistance.ToString("F1")
     + " 첫 타격 후 체력=" + healthAfterFirstHit + " 1.7초 뒤 체력=" + healthLater
     + " 추락 전사=" + over + " 조작 꺼짐=" + controlOff
     + " 장면 다시 시작=" + (loop == null && newLoop != null && !newLoop.IsOver)
     + " 새 플레이어 체력=" + (newPlayer != null ? newPlayer.Body.Health.Current.ToString() : "없음")
     + " 적 수=" + Object.FindObjectsByType<EnemyCharger>(FindObjectsSortMode.None).Length;
