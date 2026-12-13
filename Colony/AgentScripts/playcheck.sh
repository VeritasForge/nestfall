#!/bin/bash
# 열려 있는 Unity 에디터에서 재생 상태로 들어가 확인용 C# 스크립트 하나를 실행하고 결과를 보여 준 뒤 재생을 끝낸다.
# 사용: AgentScripts/playcheck.sh AgentScripts/checks/<파일>.cs [대기 시간 초]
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
unity command script eval --file "$FILE" --timeout "$TIMEOUT" --project-path "$PROJECT" 2>&1 | grep -v "^warning: .*CS0618" | head -30
echo "console: $(unity command console status --project-path "$PROJECT" --format json 2>/dev/null | grep -o '"consoleErrors":[0-9]*')"
unity command editor.playmode stop --project-path "$PROJECT" >/dev/null 2>&1
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
