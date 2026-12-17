// 캡처용: 처음 출동의 조작법이 떠 있게 둔다(인트로는 playcheck가 건너뛰고, 그 앞에 다른 글이 있으면 닫는다). 수송선 장면을 연 채로 돌린다.
using UnityEngine;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var message = Object.FindAnyObjectByType<MessageScreen>();
for (int i = 0; i < 3 && message.IsOpen && message.TitleText != Colony.Core.ControlsText.Title; i++) message.Close();
return "controls shown: " + message.TitleText;
