// 실제 키 입력(= 와 -)으로 마우스 감도가 10%씩 바뀌고, 화면에 안내가 뜨고, 값이 저장되는지 확인한다.
// 끝나면 저장된 값을 확인 전 상태로 되돌린다(저장된 값이 없었으면 지운다).
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Colony.Game;

const string key = "Colony.MouseSensitivity";
var p = Object.FindAnyObjectByType<Player>();
var hud = Object.FindAnyObjectByType<Hud>();
float start = p.Look.Sensitivity;
bool hadSaved = PlayerPrefs.HasKey(key);
float savedBefore = PlayerPrefs.GetFloat(key, 0f);

async System.Threading.Tasks.Task Press(Key k)
{
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
    int f = Time.frameCount;
    await Wait.Until(() => Time.frameCount > f + 1, timeoutMs: 5000, pollMs: 1);
    InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
    f = Time.frameCount;
    await Wait.Until(() => Time.frameCount > f + 1, timeoutMs: 5000, pollMs: 1);
}

await Press(Key.Equals);
float up = p.Look.Sensitivity;
bool notice = hud.SensitivityNoticeVisible;
string text = hud.SensitivityNoticeText;
float saved = PlayerPrefs.GetFloat(key, -1f);
await Press(Key.Minus);
float down = p.Look.Sensitivity;
if (hadSaved) PlayerPrefs.SetFloat(key, savedBefore); else PlayerPrefs.DeleteKey(key);
PlayerPrefs.Save();
return $"시작 {start} → '=' 뒤 {up} (안내 보임={notice}, '{text}', 저장 {saved}) → '-' 뒤 {down} | 저장 값 되돌림: {(hadSaved ? savedBefore.ToString() : "없음")}";
