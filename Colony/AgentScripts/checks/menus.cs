// 메뉴 한 바퀴(수송선 장면): playcheck가 시작 화면을 넘겼는지 보고, 출동 안내·조작법을 닫은 뒤
// 멈춤 메뉴를 열어 시간이 멈추는지, 조작법·설정(처음부터 다시 보임)을 열고 닫은 뒤 메뉴가 남는지, 닫으면 시간이 돌아오는지 본다.
// 끝에 멈춤 메뉴를 열어 둔다(캡처용). 수송선 장면을 연 채로 돌린다.
using UnityEngine;
using Colony.Game;

var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var title = Object.FindAnyObjectByType<TitleScreen>();
string titleState = title != null && !title.IsOpen && TitleScreen.ShownThisLaunch ? "passed" : "NOT passed";
var message = Object.FindAnyObjectByType<MessageScreen>();
string pages = message.TitleText;
for (int i = 0; i < 3 && message.IsOpen; i++)
{
    message.Close();
    if (message.IsOpen) pages += " → " + message.TitleText;
}
await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);
await Wait.Until(() => Time.frameCount > 0, timeoutMs: 500);

var pause = Object.FindAnyObjectByType<PauseMenu>();
pause.Open();
float pausedScale = Time.timeScale;
pause.Choose(PauseMenu.Choice.Controls);
string controls = message.TitleText;
bool hiddenUnderControls = !pause.Visible;
message.Close();
var settings = Object.FindAnyObjectByType<SettingsScreen>();
pause.Choose(PauseMenu.Choice.Settings);
bool startOver = settings.StartOverVisible;
settings.Close();
bool stillOpen = pause.IsOpen && pause.Visible;
pause.Close();
float resumedScale = Time.timeScale;
pause.Open();
return $"title: {titleState}\npages: {pages}\npaused timeScale {pausedScale}\ncontrols {controls}, menu hidden={hiddenUnderControls}\n" +
       $"start over visible {startOver}, menu back={stillOpen}\nresumed timeScale {resumedScale}";
