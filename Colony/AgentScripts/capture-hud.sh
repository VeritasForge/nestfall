#!/bin/bash
# 재생 상태에서 화면 표시를 1920×1080으로 두 장 캡처한다: 평소(체력 68, 탄창 18, 대시 1칸 사용), 전사.
# 사용: AgentScripts/capture-hud.sh <저장할 폴더> <파일 이름 앞부분>
export PATH="$HOME/.unity/bin:$PATH"
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="$1"; NAME="$2"
mkdir -p "$OUT"
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
unity command editor set_auto_tick --project-path "$PROJECT" >/dev/null 2>&1
unity command editor.playmode set_run_in_background --project-path "$PROJECT" >/dev/null 2>&1
unity command editor.playmode start --project-path "$PROJECT" >/dev/null 2>&1
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
unity command job wait --project-path "$PROJECT" -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 10 2>&1 | grep -m1 "met:"
unity command script eval 'var p = UnityEngine.Object.FindAnyObjectByType<Colony.Game.Player>(); p.SetControlEnabled(false); p.Body.ApplyDamage(32); for (int i = 0; i < 6; i++) p.Weapon.Ammo.TryConsume(); p.transform.Rotate(0f, 180f, 0f); p.transform.Rotate(0f, 180f, 0f); p.Motor.RequestDash(); return "normal";' --project-path "$PROJECT" 2>&1 | grep -m1 result
perl -e 'select(undef,undef,undef,0.4)'
unity command capture game_view --project-path "$PROJECT" -- --source camera --overlay true --width 1920 --height 1080 --output-path "$OUT/$NAME-normal.png" 2>&1 | grep -m1 bytes
unity command script eval 'UnityEngine.Object.FindAnyObjectByType<Colony.Game.Player>().Body.ApplyDamage(1000); return "dead";' --project-path "$PROJECT" 2>&1 | grep -m1 result
perl -e 'select(undef,undef,undef,0.3)'
unity command capture game_view --project-path "$PROJECT" -- --source camera --overlay true --width 1920 --height 1080 --output-path "$OUT/$NAME-death.png" 2>&1 | grep -m1 bytes
echo "console: $(unity command console status --project-path "$PROJECT" --format json 2>/dev/null | grep -o '"consoleErrors":[0-9]*')"
unity command editor.playmode stop --project-path "$PROJECT" >/dev/null 2>&1
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
# 검사·재생 중 글꼴에 쌓인 글자를 에디터 안에서 비워, 글꼴 파일을 git의 판과 같게 둔다(Assets/Game/Editor/FontCleanup.cs).
unity command script eval --project-path "$PROJECT" --format json -- --code 'return Colony.EditorTools.FontCleanup.ClearAll();' 2>/dev/null | grep -o 'fonts:[^"]*'
