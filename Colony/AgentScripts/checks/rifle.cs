// 표적을 조준해 쏘면 사라지는지, 자기 몸에 맞지 않는지, 탄약을 다 쓴 뒤 사격·재장전을 요청해도 오류가 없는지 확인한다.
// 장면에 표적이 있어야 한다: 먼저 ArenaBuilder.BuildTargets, 끝나면 ArenaBuilder.RemoveTargets.
using UnityEngine;
using Colony.Game;

var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var target = GameObject.Find("Target Left");
var pivot = p.GetComponentInChildren<Camera>().transform.parent;   // 카메라 자체는 반동·흔들림이 매 프레임 덮어쓴다
p.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(target.transform.position - pivot.position, Vector3.up));
pivot.rotation = Quaternion.LookRotation(target.transform.position - pivot.position);
int targetsBefore = Object.FindObjectsByType<Damageable>(FindObjectsSortMode.None).Length;

p.Weapon.SetFireHeld(true);
float end = Time.time + 1f;
await Wait.Until(() => target == null || Time.time > end);
bool destroyed = target == null;
int loadedAfterKill = p.Weapon.Ammo.Loaded;

// 남은 탄약을 전부 비운 뒤, 빈 총으로 사격과 재장전을 요청한다
p.Weapon.SetFireHeld(false);
end = Time.time + 1.5f;
await Wait.Until(() => !p.Weapon.IsReloading || Time.time > end);
while (!p.Weapon.Ammo.IsEmpty) { while (p.Weapon.Ammo.TryConsume()) { } p.Weapon.Ammo.Reload(); }
p.Weapon.SetFireHeld(true);
bool empty = p.Weapon.Ammo.IsEmpty;
p.Weapon.RequestReload();
end = Time.time + 0.5f;
await Wait.Until(() => Time.time > end);
p.Weapon.SetFireHeld(false);
return "표적 사라짐=" + destroyed + " (표적 수 " + targetsBefore + ") 표적 제거 후 탄창=" + loadedAfterKill
     + " 탄약 소진=" + empty + " 재장전 중=" + p.Weapon.IsReloading
     + " 탄창/예비=" + p.Weapon.Ammo.Loaded + "/" + p.Weapon.Ammo.Reserve;
