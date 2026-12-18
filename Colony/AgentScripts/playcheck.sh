#!/bin/bash
# 열려 있는 Unity 에디터에서 재생 상태로 들어가 확인용 C# 스크립트 하나를 실행하고 결과를 보여 준 뒤 재생을 끝낸다.
# 사용: AgentScripts/playcheck.sh AgentScripts/checks/<파일>.cs [대기 시간 초] [캡처 파일.png]
# 캡처 파일을 주면 확인 스크립트가 끝난 화면을 1920×1080으로 찍은 뒤 재생을 끝낸다.
# PLAYCHECK_EXTRA를 주면 그 뒤에 코드를 하나씩 실행하며 더 찍는다(아래 참고).
export PATH="$HOME/.unity/bin:$PATH"
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
bash "$(dirname "$0")/wait-idle.sh"
FILE="$1"; TIMEOUT="${2:-60}"
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
unity command editor set_auto_tick --project-path "$PROJECT" >/dev/null 2>&1
unity command editor.playmode set_run_in_background --project-path "$PROJECT" >/dev/null 2>&1
unity command editor.playmode start --project-path "$PROJECT" >/dev/null 2>&1
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
unity command job wait --project-path "$PROJECT" -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 10 2>&1 | grep -m1 "met:"
perl -e 'select(undef,undef,undef,0.5)'
# Jay의 저장 파일을 쓰지 않게: 저장 위치를 임시 파일(매번 처음 상태)로 바꾸고, 이미 시작한 판에도 알린다.
# 수송선의 시작 화면이 떠 있으면 저장 위치를 바꾼 뒤에 "시작"을 눌러 넘긴다(그래서 수송선은 임시 진행을 읽는다).
# 처음 출동의 이야기 인트로는 건너뛴다(확인 스크립트는 그다음의 조작법 글부터 본다). 판의 강하 장면도 끄고 이미 돌고 있으면 멈춘다
# (Disabled는 재생 중 장면이 바뀌어도 남고, 재생을 시작할 때마다 되돌아간다).
# 이 값은 재생을 시작할 때마다 되돌아가므로(SaveStore.ResetOnPlay) Jay의 다음 플레이에는 남지 않는다.
SAVE_LINE=$(unity command script eval --project-path "$PROJECT" -- --code '
var path = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "playcheck-progress.json");
if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
var temp = new Colony.Game.SaveStore(path);
Colony.Game.DropSequence.Disabled = true;
foreach (var drop in UnityEngine.Object.FindObjectsByType<Colony.Game.DropSequence>(UnityEngine.FindObjectsSortMode.None)) drop.Stop();
Colony.Game.SaveStore.Default = temp;
foreach (var run in UnityEngine.Object.FindObjectsByType<Colony.Game.RunDirector>(UnityEngine.FindObjectsSortMode.None)) run.Store = temp;
foreach (var ship in UnityEngine.Object.FindObjectsByType<Colony.Game.ShipDirector>(UnityEngine.FindObjectsSortMode.None)) ship.Store = temp;
foreach (var title in UnityEngine.Object.FindObjectsByType<Colony.Game.TitleScreen>(UnityEngine.FindObjectsSortMode.None))
    if (title.IsOpen) title.Choose(Colony.Game.TitleScreen.Choice.Start);
foreach (var intro in UnityEngine.Object.FindObjectsByType<Colony.Game.IntroScreen>(UnityEngine.FindObjectsSortMode.None))
    if (intro.IsOpen) intro.Skip();
return "save: " + path;' 2>&1 | tail -1)
echo "$SAVE_LINE"
# 저장 위치를 못 바꿨으면 확인 스크립트를 돌리지 않는다(Jay의 저장 파일을 쓰게 되므로).
case "$SAVE_LINE" in
  save:*) ;;
  *) echo "저장 위치를 임시 파일로 바꾸지 못해 확인을 멈춘다" >&2
     unity command editor.playmode stop --project-path "$PROJECT" >/dev/null 2>&1
     exit 1 ;;
esac
unity command script eval --file "$FILE" --timeout "$TIMEOUT" --project-path "$PROJECT" 2>&1 | grep -v "^warning: .*CS0618" | head -30
if [ -n "$3" ]; then
  unity command capture game_view --project-path "$PROJECT" -- --source camera --overlay true --width 1920 --height 1080 --output-path "$3" 2>&1 | tail -1
fi
# 같은 장면에서 값만 바꿔 더 찍기: PLAYCHECK_EXTRA="코드1::파일1.png;;코드2::파일2.png" (코드는 한 줄 C#, 실행한 뒤 그 화면을 찍는다)
if [ -n "$PLAYCHECK_EXTRA" ]; then
  printf '%s' "$PLAYCHECK_EXTRA" | awk 'BEGIN{RS=";;"} {print}' | while IFS= read -r PAIR; do
    [ -z "$PAIR" ] && continue
    CODE="${PAIR%%::*}"; SHOT="${PAIR##*::}"
    unity command script eval --project-path "$PROJECT" -- --code "$CODE" </dev/null 2>&1 | tail -1
    perl -e 'select(undef,undef,undef,0.5)'
    unity command capture game_view --project-path "$PROJECT" -- --source camera --overlay true --width 1920 --height 1080 --output-path "$SHOT" </dev/null 2>&1 | tail -1
  done
fi
echo "console: $(unity command console status --project-path "$PROJECT" --format json 2>/dev/null | grep -o '"consoleErrors":[0-9]*')"
unity command editor.playmode stop --project-path "$PROJECT" >/dev/null 2>&1
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
# 검사·재생 중 글꼴에 쌓인 글자를 에디터 안에서 비워, 글꼴 파일을 git의 판과 같게 둔다(Assets/Game/Editor/FontCleanup.cs).
unity command script eval --project-path "$PROJECT" --format json -- --code 'return Colony.EditorTools.FontCleanup.ClearAll();' 2>/dev/null | grep -o 'fonts:[^"]*'
