// 산탄총: 재생 중 쥐여 주고, 4m 앞에 멈춰 선 떼 생물(체력 50)을 한 발에 쓰러뜨리는지 확인한다.
using UnityEngine;
using UnityEditor;
using Colony.Game;

Object.FindAnyObjectByType<WaveSpawner>().enabled = false;
var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var shotgun = AssetDatabase.LoadAssetAtPath<WeaponTuning>("Assets/Game/Tuning/Shotgun.asset");
bool isNew = p.Weapon.Give(shotgun);

var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Charger.prefab");
var tuning = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyTuning>("Assets/Game/Tuning/Charger.asset"));
tuning.moveSpeed = 0f;
var view = p.GetComponentInChildren<Camera>().transform;
Vector3 spot = p.transform.position + p.transform.forward * 4f;
var enemy = Object.Instantiate(prefab, spot, Quaternion.identity).GetComponent<Enemy>();
enemy.Init(tuning, p.Body);
view.parent.localRotation = Quaternion.Euler(12f, 0f, 0f);      // 눈높이 1.65m에서 4m 앞 몸통(0.5m)을 겨눈다

float wait = Time.time + PlayerWeapon.SwitchSeconds + 0.1f;
await Wait.Until(() => Time.time > wait);
int loadedBefore = p.Weapon.Ammo.Loaded;
p.Weapon.SetFireHeld(true);
int f = Time.frameCount;
await Wait.Until(() => Time.frameCount > f + 1, pollMs: 1);
p.Weapon.SetFireHeld(false);
await Wait.Until(() => enemy == null || Time.frameCount > f + 10, pollMs: 1);
return $"새 무기={isNew} 이름={p.Weapon.Current.Tuning.displayName} 탄창 {loadedBefore}→{p.Weapon.Ammo.Loaded} 한 발에 처치={enemy == null}";
