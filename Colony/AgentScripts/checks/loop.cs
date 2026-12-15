// 한 바퀴: 처음 켠 수송선(출동 안내) → 강하 → 9구역 → 둥지 중심의 보스 → 엔딩을 끝까지 넘김 → 수송선에서 깨어남.
// 저장 파일(playcheck.sh가 바꿔 둔 임시 파일)에 출동 1, 엔딩 봄, 샘플, 가장 빠른 완주가 남는지 본다. 수송선 장면을 연 채로 돌린다.
// 오래 걸리므로(구역 적이 다 나오기를 기다림) 대기 시간을 넉넉히(600초) 준다.
// 4단계: 낸 소리 사건 수(SoundBoard.Played)와 음악이 바뀐 차례(MusicPlayer.Current)도 출력한다.
using System.Collections.Generic;
using UnityEngine;
using Colony.Game;

var heard = new Dictionary<SoundCue, int>();
System.Action<SoundCue> listen = c => heard[c] = heard.TryGetValue(c, out var n) ? n + 1 : 1;
SoundBoard.Played += listen;
var music = new List<MusicTrack>();
var watchMusic = new System.Threading.CancellationTokenSource();
async void Watch()
{
    while (!watchMusic.IsCancellationRequested)
    {
        if (music.Count == 0 || music[music.Count - 1] != MusicPlayer.Current) music.Add(MusicPlayer.Current);
        await System.Threading.Tasks.Task.Yield();
    }
}
Watch();
var ship = Object.FindAnyObjectByType<ShipDirector>();
await Wait.Until(() => ship.Progress != null, timeoutMs: 5000);
var message = Object.FindAnyObjectByType<MessageScreen>();
string briefing = message.TitleText;
for (int i = 0; i < 3 && message.IsOpen; i++) message.Close();   // 출동 안내, 조작법
await Wait.Until(() => !ship.ScreenOpen, timeoutMs: 2000);
foreach (var terminal in Object.FindObjectsByType<Terminal>(FindObjectsSortMode.None))
    if (terminal.Prompt == "강하") terminal.Use();

RunDirector run = null;
await Wait.Until(() => (run = Object.FindAnyObjectByType<RunDirector>()) != null && run.CurrentZone != null, timeoutMs: 15000);
var p = Object.FindAnyObjectByType<Player>();
var supplies = Object.FindAnyObjectByType<SupplyScreen>();
var controller = p.GetComponent<CharacterController>();
p.Invulnerable = true;
int last = run.Plan.ZoneOrder.Count + 1;
for (int depth = 1; depth <= last; depth++)
{
    var zone = depth == 1 ? run.CurrentZone : run.NextZone;
    controller.enabled = false;
    p.transform.position = zone.Entry.position + new Vector3(0f, 0.1f, 4f);
    controller.enabled = true;
    await Wait.Until(() => run.CurrentZone == zone && (run.InBossFight || zone.Encounter.Wave == 1), timeoutMs: 5000);
    float end = Time.realtimeSinceStartup + 120f;
    await Wait.Until(() =>
    {
        foreach (var enemy in new List<Enemy>(zone.Encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(int.MaxValue / 2);
        return zone.Encounter.IsCleared || Time.realtimeSinceStartup > end;
    }, timeoutMs: 125000);
    if (depth == last) break;
    await Wait.Until(() => supplies.IsOpen || zone.ExitDoor.IsOpen, timeoutMs: 3000);
    if (supplies.IsOpen) supplies.Choose(0);
}

var ending = Object.FindAnyObjectByType<EndingScreen>();
await Wait.Until(() => ending.IsOpen, timeoutMs: 5000);
int pages = ending.PageCount;
string record = "";
while (ending.IsOpen)
{
    float ready = Time.realtimeSinceStartup + 1.1f;
    await Wait.Until(() => Time.realtimeSinceStartup > ready, timeoutMs: 3000);
    if (ending.PageIndex == pages - 1) record = ending.PageText.Replace("\n", " | ");
    ending.Advance();
}

ShipDirector back = null;
await Wait.Until(() => (back = Object.FindAnyObjectByType<ShipDirector>()) != null && back.Progress != null, timeoutMs: 15000);
var wake = Object.FindAnyObjectByType<MessageScreen>();
await Wait.Until(() => wake.IsOpen, timeoutMs: 3000);
var saved = SaveStore.Default.Load();
watchMusic.Cancel();
SoundBoard.Played -= listen;
var heardText = new List<string>();
foreach (var pair in heard) heardText.Add(pair.Key + " " + pair.Value);
return $"처음 '{briefing}' → 엔딩 {pages}장, 기록 장: {record}\n" +
       $"돌아온 글 '{wake.TitleText}' / {wake.BodyText.Replace("\n", " | ")}\n" +
       $"저장({SaveStore.Default.Path}): 출동 {saved.Sorties}, 엔딩 봄 {saved.EndingSeen}, 샘플 {saved.Samples}, 가장 빠른 완주 {saved.BestClearSeconds:0}초" +
       $"\n소리 사건: {string.Join(", ", heardText)}\n음악 차례: {string.Join(" → ", music)}";
