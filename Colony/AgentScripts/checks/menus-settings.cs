// 캡처용: 출동 안내·조작법을 닫은 뒤 멈춤 메뉴에서 설정을 열어 둔다. 수송선 장면을 연 채로 돌린다.
using UnityEngine;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var message = Object.FindAnyObjectByType<MessageScreen>();
for (int i = 0; i < 3 && message.IsOpen; i++) message.Close();
await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);
var pause = Object.FindAnyObjectByType<PauseMenu>();
pause.Open();
pause.Choose(PauseMenu.Choice.Settings);
return "settings shown";
