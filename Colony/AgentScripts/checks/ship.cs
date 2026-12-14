// 수송선 한 바퀴: 처음 켠 수송선의 출동 안내를 닫고, 강하정으로 판을 시작한 뒤 전사해 수송선으로 돌아와 깨어남 글을 본다.
// playcheck.sh가 저장 위치를 임시 파일로 바꿔 두므로 판의 결과는 그 파일에 쌓인다(Jay의 저장 파일은 건드리지 않는다).
// 수송선 장면을 연 채로 돌린다. 끝난 화면은 깨어남 글이다(캡처용).
using UnityEngine;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var message = Object.FindAnyObjectByType<MessageScreen>();
string first = message.TitleText;
bool unarmed = !Object.FindAnyObjectByType<Player>().Armed;
message.Close();
await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);

Terminal pod = null;
foreach (var terminal in Object.FindObjectsByType<Terminal>(FindObjectsSortMode.None))
    if (terminal.Prompt == "강하") pod = terminal;
pod.Use();

RunDirector run = null;
await Wait.Until(() => (run = Object.FindAnyObjectByType<RunDirector>()) != null && run.CurrentZone != null, timeoutMs: 15000);
string store = run.Store.Path;
var player = Object.FindAnyObjectByType<Player>();
bool armedInRun = player.Armed;
player.Body.ApplyDamage(int.MaxValue);

ShipDirector back = null;
await Wait.Until(() => (back = Object.FindAnyObjectByType<ShipDirector>()) != null && back.Progress != null, timeoutMs: 15000);
var wake = Object.FindAnyObjectByType<MessageScreen>();
await Wait.Until(() => wake.IsOpen, timeoutMs: 3000);
return $"처음 글 '{first}', 수송선에서 총 없음={unarmed}\n판의 저장 위치 {store}, 판에서 총 있음={armedInRun}\n" +
       $"돌아온 글 '{wake.TitleText}' / {wake.BodyText.Replace("\n", " | ")}\n출동 {back.Progress.Sorties}, 가진 시료 {back.Progress.Samples}";
