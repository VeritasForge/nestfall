// 수송선 한 바퀴: 처음 켠 수송선의 출동 안내를 닫고, 장비 단말기에서 강화 방탄복과 산탄총 휴대를 해금한 뒤(샘플 500을 준다)
// 강하정으로 판을 시작해 시작 장비(체력 120, 무기 2칸)를 보고, 전사해 수송선으로 돌아와 깨어남 글을 본다.
// playcheck.sh가 저장 위치를 임시 파일로 바꿔 두므로 판의 결과는 그 파일에 쌓인다(Jay의 저장 파일은 건드리지 않는다).
// 수송선 장면을 연 채로 돌린다. 끝난 화면은 깨어남 글이다(캡처용).
using UnityEngine;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var message = Object.FindAnyObjectByType<MessageScreen>();
string first = message.TitleText;
bool unarmed = !Object.FindAnyObjectByType<Player>().Armed;
for (int i = 0; i < 3 && message.IsOpen; i++) message.Close();   // 출동 안내, 조작법
await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);

Terminal pod = null, armoryTerminal = null;
foreach (var terminal in Object.FindObjectsByType<Terminal>(FindObjectsSortMode.None))
{
    if (terminal.Prompt == "강하") pod = terminal;
    if (terminal.Prompt == "장비 해금") armoryTerminal = terminal;
}
ship.Progress.RecordRun(new Colony.Core.RunResult { Samples = 500 });
armoryTerminal.Use();
var armory = Object.FindAnyObjectByType<ArmoryScreen>();
armory.Click(0);
armory.Click(2);
string armoryRows = armory.RowText(0) + " / " + armory.RowText(2) + " / " + armory.SamplesText;
armory.Close();
await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);
pod.Use();

RunDirector run = null;
await Wait.Until(() => (run = Object.FindAnyObjectByType<RunDirector>()) != null && run.CurrentZone != null, timeoutMs: 15000);
string store = run.Store.Path;
var player = Object.FindAnyObjectByType<Player>();
bool armedInRun = player.Armed;
string loadout = $"체력 {player.Body.Health.Current}/{player.Body.Health.Max}, 무기 {player.Weapon.Slots.Count}칸, 손에 {player.Weapon.Current.Tuning.displayName}";
player.Body.ApplyDamage(int.MaxValue);

ShipDirector back = null;
await Wait.Until(() => (back = Object.FindAnyObjectByType<ShipDirector>()) != null && back.Progress != null, timeoutMs: 15000);
var wake = Object.FindAnyObjectByType<MessageScreen>();
await Wait.Until(() => wake.IsOpen, timeoutMs: 3000);
return $"처음 글 '{first}', 수송선에서 총 없음={unarmed}\n해금 {armoryRows}\n판의 저장 위치 {store}, 판에서 총 있음={armedInRun}, {loadout}\n" +
       $"돌아온 글 '{wake.TitleText}' / {wake.BodyText.Replace("\n", " | ")}\n출동 {back.Progress.Sorties}, 가진 샘플 {back.Progress.Samples}";
