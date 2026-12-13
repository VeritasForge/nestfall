#!/bin/bash
# 열려 있는 Unity 에디터에서 스크립트를 다시 컴파일하고, 오류가 있으면 보여 주고 0이 아닌 값으로 끝난다.
export PATH="$HOME/.unity/bin:$PATH"
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
bash "$(dirname "$0")/wait-idle.sh"
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
unity command script recompile --project-path "$PROJECT" >/dev/null 2>&1
STATUS=""
for i in $(seq 1 60); do
  STATUS=$(unity command script recompile_status --project-path "$PROJECT" --format json 2>/dev/null)
  echo "$STATUS" | grep -q '"status":"completed"\|"status":"up_to_date"\|"failed":true' && break
  perl -e 'select(undef,undef,undef,2)'
done
unity status --until-ready --project-path "$PROJECT" >/dev/null 2>&1
echo "$STATUS" | python3 -c '
import sys, json
try:
    d = json.load(sys.stdin)
except Exception:
    print("컴파일 상태를 읽지 못했다"); sys.exit(2)
for e in d.get("errors", [])[:12]:
    print(str(e)[:260])
print("compile: status=%s failed=%s" % (d.get("status"), d.get("failed")))
sys.exit(1 if d.get("failed") else 0)
'
