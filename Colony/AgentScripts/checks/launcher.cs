// 유탄 발사기: 재생 중 쥐여 주고, 5m 앞에 모여 선 떼 생물 3마리의 발밑으로 한 발 쏴서 몇 마리가 쓰러지는지 본다.
// (8m 앞이면 방 가운데 상자가 폭발을 가려 아무도 맞지 않는다 — 벽·엄폐물이 폭발을 막는 것이 정상 동작이다)
using UnityEngine;
using UnityEditor;
using Colony.Game;

Object.FindAnyObjectByType<WaveSpawner>().enabled = false;
foreach (var early in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.Destroy(early.gameObject);   // 이미 나온 웨이브 적이 탄 길을 막지 않게
await Wait.Until(() => Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Length == 0);
var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var launcher = AssetDatabase.LoadAssetAtPath<WeaponTuning>("Assets/Game/Tuning/Launcher.asset");
bool isNew = p.Weapon.Give(launcher);

var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Charger.prefab");
var tuning = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyTuning>("Assets/Game/Tuning/Charger.asset"));
tuning.moveSpeed = 0f;
Vector3 center = p.transform.position + p.transform.forward * 5f;
var enemies = new System.Collections.Generic.List<Enemy>();
foreach (var offset in new[] { Vector3.zero, Vector3.right * 1.2f, Vector3.left * 1.2f })
{
    var e = Object.Instantiate(prefab, center + offset, Quaternion.identity).GetComponent<Enemy>();
    e.Init(tuning, p.Body);
    enemies.Add(e);
}
var pivot = p.GetComponentInChildren<Camera>().transform.parent;
Vector3 eye = pivot.position;
pivot.rotation = Quaternion.LookRotation(center - eye);         // 가운데 적의 발밑을 겨눈다(포물선이라 조금 앞에 떨어진다)

float wait = Time.time + PlayerWeapon.SwitchSeconds + 0.1f;
await Wait.Until(() => Time.time > wait);
int healthBefore = p.Body.Health.Current;
var blasts = new System.Collections.Generic.List<string>();
System.Action<Vector3, float> log = (at, r) => blasts.Add(at.ToString("F2"));
Explosion.Detonated += log;
string eyeAt = pivot.position.ToString("F2") + " 겨눈 방향 " + pivot.forward.ToString("F2");
p.Weapon.SetFireHeld(true);
int f = Time.frameCount;
await Wait.Until(() => Time.frameCount > f + 1, pollMs: 1);
p.Weapon.SetFireHeld(false);
wait = Time.time + 1.5f;
await Wait.Until(() => Time.time > wait);
int dead = enemies.FindAll(e => e == null).Count;
Explosion.Detonated -= log;
return $"눈 {eyeAt} | 폭발 위치 [{string.Join(", ", blasts)}] | 적 가운데 {center.ToString("F2")} | 새 무기={isNew} 이름={p.Weapon.Current.Tuning.displayName} 탄창={p.Weapon.Ammo.Loaded} 쓰러진 적 {dead}/3, 내 체력 {healthBefore}→{p.Body.Health.Current}";
