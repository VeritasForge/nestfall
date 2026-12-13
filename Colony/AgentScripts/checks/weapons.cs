// 무기 칸: 재생 중 산탄총(임시 수치)을 쥐여 주고, 실제 숫자 키 1·2로 바꿔지는지와 화면 표시를 확인한다.
// 끝에서 에디터를 멈춰 두므로 바로 캡처할 수 있다.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Colony.Game;

var p = Object.FindAnyObjectByType<Player>();
var hud = Object.FindAnyObjectByType<Hud>();
var shotgun = ScriptableObject.CreateInstance<WeaponTuning>();
shotgun.displayName = "산탄총";
shotgun.magazineSize = 6; shotgun.startReserve = 18; shotgun.reserveMax = 36; shotgun.pickupAmount = 2;

async System.Threading.Tasks.Task Press(Key k)
{
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
    int f = Time.frameCount;
    await Wait.Until(() => Time.frameCount > f + 1, timeoutMs: 5000, pollMs: 1);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    f = Time.frameCount;
    await Wait.Until(() => Time.frameCount > f + 1, timeoutMs: 5000, pollMs: 1);
}

bool isNew = p.Weapon.Give(shotgun);
int afterGive = p.Weapon.CurrentIndex;
await Press(Key.Digit1);
int after1 = p.Weapon.CurrentIndex;
string name1 = hud.WeaponNameText;
await Press(Key.Digit3);                       // 없는 칸
int after3 = p.Weapon.CurrentIndex;
await Press(Key.Digit2);
int after2 = p.Weapon.CurrentIndex;
UnityEditor.EditorApplication.isPaused = true;
return $"새 무기={isNew} 얻은 뒤 칸={afterGive} | 1 → 칸 {after1} ('{name1}') | 3(없음) → 칸 {after3} | 2 → 칸 {after2} ('{hud.WeaponNameText}') | 표시: {hud.WeaponSlotsText}";
