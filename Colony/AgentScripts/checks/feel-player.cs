// 1초 연사하는 동안 총구 섬광이 켜지고 화면이 위로 튀는지, 멈춘 뒤 원래대로 돌아오는지, 맞으면 화면이 흔들리는지 확인한다.
using UnityEngine;
using Colony.Game;

var waves = Object.FindAnyObjectByType<WaveSpawner>();
waves.enabled = false;
var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
var muzzle = p.GetComponentInChildren<MuzzleFlash>(true);
var view = p.GetComponentInChildren<ViewKick>().transform;
int shots = 0, litFrames = 0, frames = 0;
float maxUp = 0f;
p.Weapon.Fired += () => shots++;
p.Weapon.SetFireHeld(true);
float end = Time.time + 1f;
await Wait.Until(() =>
{
    frames++;
    if (muzzle.IsLit) litFrames++;
    maxUp = Mathf.Max(maxUp, view.forward.y - view.parent.forward.y);
    return Time.time > end;
});
p.Weapon.SetFireHeld(false);
end = Time.time + 0.4f;
await Wait.Until(() => Time.time > end);
float settled = Vector3.Angle(view.forward, view.parent.forward);

p.Body.ApplyDamage(5);
float maxShake = 0f;
end = Time.time + 0.1f;
await Wait.Until(() => { maxShake = Mathf.Max(maxShake, Vector3.Angle(view.forward, view.parent.forward)); return Time.time > end; });
return "발사=" + shots + " 섬광 켜진 프레임 비율=" + (litFrames * 100 / Mathf.Max(1, frames)) + "% 최대 위로 튐(y)=" + maxUp.ToString("F3")
     + " 멈춘 뒤 각도=" + settled.ToString("F3") + " 피격 흔들림 최대 각도=" + maxShake.ToString("F2") + " 섬광 남음=" + muzzle.IsLit;
