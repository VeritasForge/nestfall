#!/bin/bash
# 열려 있는 Unity 에디터에서 모든 자동 검사(EditMode + PlayMode)를 돌리고 결과를 요약한다.
# 실패가 있거나 검사가 하나도 없으면 0이 아닌 값으로 끝난다.
# 알려진 흔들림 하나는 그 검사만 한 번 더 돌린다(아래 KNOWN_FLAKE). 다시 돌린 것은 결과에 "흔들림 다시 돌림"으로 남긴다.
# 사용: AgentScripts/run-tests.sh [editor|playmode|all]
export PATH="$HOME/.unity/bin:$PATH"
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
bash "$(dirname "$0")/wait-idle.sh"
MODE="${1:-all}"
FLAKY_LIST="$(mktemp)"
trap 'rm -f "$FLAKY_LIST"' EXIT
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
unity command editor set_auto_tick --project-path "$PROJECT" >/dev/null 2>&1
unity command editor.playmode set_run_in_background --project-path "$PROJECT" >/dev/null 2>&1

# 검사를 시작하고 끝날 때까지 기다린 뒤 결과(JSON)를 STATUS에 담는다. 시작하지 못하면(모르는 모드, 에디터가 바쁨) 1.
# 시작하지 못한 채 기다리면 test status가 지난 검사의 결과를 보여 주므로 거기서 멈춘다.
run_and_wait() {
  local start
  if ! start=$(unity command test run "$@" --async-tests true --project-path "$PROJECT" 2>&1); then
    echo "검사를 시작하지 못했다: $(echo "$start" | grep -m1 -i error)"
    return 1
  fi
  STATUS=""
  for i in $(seq 1 120); do
    perl -e 'select(undef,undef,undef,2)'
    STATUS=$(unity command test status --project-path "$PROJECT" --format json 2>/dev/null)
    echo "$STATUS" | grep -q '"status":"completed"' && break
  done
}

# 결과를 요약한다. 0 = 모두 통과, 1 = 실패, 3 = 실패가 모두 알려진 흔들림(그 검사 이름을 FLAKY_LIST에 적는다).
# 알려진 흔들림: PlayMode 입력 검사(InputTestFixture)의 첫 검사가 가끔 입력 시스템 안에서
# ArgumentNullException(statePtr, InputActionState.OnBeforeInitialUpdate)으로 실패한다. 그 검사만 다시 돌리면 통과한다.
# 우리 코드가 아니라 검사용 가짜 입력 장치와 실제 입력 갱신이 겹칠 때 나는 것으로 보이며(2026-12-19 조사), 원인을 고치지 못했다.
summarize() {
  echo "$STATUS" | python3 -c '
import sys, json
try:
    d = json.load(sys.stdin)
except Exception:
    print("검사 결과를 읽지 못했다"); sys.exit(2)
s = d.get("summary", {})
failed = [r for r in d.get("results", []) if r.get("status") != "Passed"]
for r in failed:
    print("FAIL", r.get("fullName"), (r.get("message") or "").strip()[:300])
print("tests: total=%s passed=%s failed=%s skipped=%s" % (s.get("total"), s.get("passed"), s.get("failed"), s.get("skipped")))
if d.get("status") == "completed" and s.get("total", 0) > 0 and s.get("failed", 1) == 0:
    sys.exit(0)
def known_flake(r):
    text = (r.get("message") or "") + (r.get("stackTrace") or r.get("stack") or "")
    return "statePtr" in text and "OnBeforeInitialUpdate" in text
if d.get("status") == "completed" and failed and len(failed) == s.get("failed") and all(map(known_flake, failed)):
    open(sys.argv[1], "w").write("\n".join(r.get("fullName") for r in failed))
    sys.exit(3)
sys.exit(1)
' "$FLAKY_LIST"
}

if run_and_wait --mode "$MODE"; then
  summarize
  CODE=$?
  if [ $CODE -eq 3 ]; then
    CODE=0
    while IFS= read -r NAME; do
      [ -z "$NAME" ] && continue
      if run_and_wait --mode all --filter "$NAME" && summarize >/dev/null; then
        echo "흔들림 다시 돌림: $NAME → 통과"
      else
        echo "흔들림 다시 돌림: $NAME → 또 실패"
        CODE=1
      fi
    done < "$FLAKY_LIST"
  fi
else
  CODE=2
fi
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
# 검사·재생 중 글꼴에 쌓인 글자를 에디터 안에서 비워, 글꼴 파일을 git의 판과 같게 둔다(Assets/Game/Editor/FontCleanup.cs).
unity command script eval --project-path "$PROJECT" --format json -- --code 'return Colony.EditorTools.FontCleanup.ClearAll();' 2>/dev/null | grep -o 'fonts:[^"]*'
exit $CODE
