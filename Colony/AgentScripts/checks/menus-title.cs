// 캡처용: 출동 안내·조작법을 닫은 뒤 시작 화면을 다시 띄워 둔다. 수송선 장면을 연 채로 돌린다.
using UnityEngine;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var message = Object.FindAnyObjectByType<MessageScreen>();
for (int i = 0; i < 3 && message.IsOpen; i++) message.Close();
Object.FindAnyObjectByType<TitleScreen>().Show(_ => { });
return "title shown";
