// 캡처용: 처음 출동의 출동 안내를 닫아 조작법이 떠 있게 둔다. 수송선 장면을 연 채로 돌린다.
using UnityEngine;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var message = Object.FindAnyObjectByType<MessageScreen>();
message.Close();
return "controls shown: " + message.TitleText;
