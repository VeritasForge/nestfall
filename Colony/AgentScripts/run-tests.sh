#!/bin/bash
# 열려 있는 Unity 에디터에서 모든 자동 검사(EditMode + PlayMode)를 돌리고 결과를 요약한다.
# 실패가 있거나 검사가 하나도 없으면 0이 아닌 값으로 끝난다.
# 사용: AgentScripts/run-tests.sh [editor|playmode|all]
export PATH="$HOME/.unity/bin:$PATH"
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
bash "$(dirname "$0")/wait-idle.sh"
MODE="${1:-all}"
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
unity command editor set_auto_tick --project-path "$PROJECT" >/dev/null 2>&1
unity command editor.playmode set_run_in_background --project-path "$PROJECT" >/dev/null 2>&1
unity command test run --mode "$MODE" --async-tests true --project-path "$PROJECT" >/dev/null 2>&1
STATUS=""
for i in $(seq 1 120); do
  perl -e 'select(undef,undef,undef,2)'
  STATUS=$(unity command test status --project-path "$PROJECT" --format json 2>/dev/null)
  echo "$STATUS" | grep -q '"status":"completed"' && break
done
echo "$STATUS" | python3 -c '
import sys, json
try:
    d = json.load(sys.stdin)
except Exception:
    print("검사 결과를 읽지 못했다"); sys.exit(2)
s = d.get("summary", {})
for r in d.get("results", []):
    if r.get("status") != "Passed":
        print("FAIL", r.get("fullName"), (r.get("message") or "").strip()[:300])
print("tests: total=%s passed=%s failed=%s skipped=%s" % (s.get("total"), s.get("passed"), s.get("failed"), s.get("skipped")))
sys.exit(0 if d.get("status") == "completed" and s.get("total", 0) > 0 and s.get("failed", 1) == 0 else 1)
'
CODE=$?
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
# 검사·재생 중 글꼴에 쌓인 글자를 에디터 안에서 비워, 글꼴 파일을 git의 판과 같게 둔다(Assets/Game/Editor/FontCleanup.cs).
unity command script eval --project-path "$PROJECT" --format json -- --code 'return Colony.EditorTools.FontCleanup.ClearAll();' 2>/dev/null | grep -o 'fonts:[^"]*'
exit $CODE
