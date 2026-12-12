// 대시를 요청하면 충전이 줄고, 충전 시간이 지나면 다시 차는지 확인한다.
using UnityEngine;
using Colony.Game;

var p = Object.FindAnyObjectByType<Player>();
p.SetControlEnabled(false);
float z0 = p.transform.position.z;
bool accepted = p.Motor.RequestDash();
int afterUse = p.Motor.Dash.Available;
float end = Time.time + 0.4f;
await Wait.Until(() => Time.time > end);
float z1 = p.transform.position.z;
end = Time.time + 1.4f;
await Wait.Until(() => Time.time > end);
return "수락=" + accepted + " 사용 직후 충전=" + afterUse + " 이동 거리=" + (z1 - z0).ToString("F2")
     + " 1.8초 뒤 충전=" + p.Motor.Dash.Available;
