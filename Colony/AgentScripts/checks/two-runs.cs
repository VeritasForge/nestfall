// 연달아 시작한 두 판: 구역 순서와 첫 보급품 카드가 판마다 다른지 본다(판의 시드는 시작할 때의 시계 값).
// 판마다 수송선의 "강하" 단말기로 판을 열고, 첫 구역의 적을 모두 처치해 보급품 카드를 기록하고 첫 카드를 고른 뒤,
// 첫 판은 다시 시작한다(수송선 장면으로 돌아간다).
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Colony.Game;

var log = new StringBuilder();
var orders = new List<string>();
var cards = new List<string>();
RunDirector last = null;
for (int i = 0; i < 2; i++)
{
    // 수송선에서 시작했으면 안내 글을 닫고 강하정으로 판을 연다(run.cs와 같은 방식).
    ShipDirector ship = null;
    await Wait.Until(() => (ship = Object.FindAnyObjectByType<ShipDirector>()) != null && ship.Progress != null, timeoutMs: 15000);
    // 떠 있는 화면(시작 화면, 이야기 인트로, 깨어남·조작법 글)을 차례로 넘긴다. 두 번째 수송선도 출동 0이면 인트로가 다시 뜬다.
    await Wait.Until(() =>
    {
        foreach (var title in Object.FindObjectsByType<TitleScreen>(FindObjectsSortMode.None))
            if (title.IsOpen) title.Choose(TitleScreen.Choice.Start);
        foreach (var intro in Object.FindObjectsByType<IntroScreen>(FindObjectsSortMode.None))
            if (intro.IsOpen) intro.Skip();
        foreach (var message in Object.FindObjectsByType<MessageScreen>(FindObjectsSortMode.None))
            if (message.IsOpen) message.Close();
        return !ship.TitleOpen && !ship.ScreenOpen;
    }, timeoutMs: 5000);
    foreach (var terminal in Object.FindObjectsByType<Terminal>(FindObjectsSortMode.None))
        if (terminal.Prompt == "강하") terminal.Use();
    RunDirector run = null;
    await Wait.Until(() =>
    {
        run = Object.FindAnyObjectByType<RunDirector>();
        return run != null && run != last && run.CurrentZone != null;
    }, timeoutMs: 15000);
    last = run;
    var p = Object.FindAnyObjectByType<Player>();
    var supplies = Object.FindAnyObjectByType<SupplyScreen>();
    p.Invulnerable = true;   // Body.Init으로 체력을 바꾸면 GameLoop의 전사 구독이 끊긴다
    p.SetControlEnabled(false);
    var zone = run.CurrentZone;
    var controller = p.GetComponent<CharacterController>();
    controller.enabled = false;
    p.transform.position = zone.Entry.position + new Vector3(0f, 0.1f, 4f);
    controller.enabled = true;
    await Wait.Until(() => zone.Encounter.Wave == 1, timeoutMs: 5000);
    float end = Time.realtimeSinceStartup + 90f;
    await Wait.Until(() =>
    {
        foreach (var enemy in new List<Enemy>(zone.Encounter.Enemies)) enemy.GetComponent<Damageable>().ApplyDamage(1000000);
        return supplies.IsOpen || Time.realtimeSinceStartup > end;
    }, timeoutMs: 95000);
    var titles = new List<string>();
    for (int c = 0; c < supplies.OptionCount; c++) titles.Add(supplies.OptionTitle(c));
    orders.Add(string.Join(",", run.Plan.ZoneOrder));
    cards.Add(string.Join(" / ", titles));
    log.Append($"판 {i + 1}: 시드 {run.Plan.Seed}, 순서 [{orders[i]}], 첫 카드 [{cards[i]}]\n");
    supplies.Choose(0);
    if (i == 0) Object.FindAnyObjectByType<GameLoop>().Restart();
}
return log.Append($"순서 다름={orders[0] != orders[1]}, 첫 카드 다름={cards[0] != cards[1]}").ToString();
