#!/bin/bash
# 성능 측정용 실행 파일을 1920x1080 창으로 띄워 섞인 적 20마리 상태의 초당 화면 수를 재고 결과 줄을 보여 준다.
# 추가 인자는 실행 파일에 넘긴다(예: -bench-enemies 0, 보스전은 -bench-boss).
# 먼저 BenchBuild.cs로 Builds/Bench/Colony.app을 만들어 둔다. 창이 15초쯤 떴다가 저절로 닫힌다.
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
APP="$PROJECT/Builds/Bench/Colony.app"
LOG="$PROJECT/Builds/Bench/bench.log"
rm -f "$LOG"
open -W -n "$APP" --args "$@" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$LOG"
grep "COLONY_BENCH" "$LOG" || { echo "결과 줄이 없다. 로그: $LOG"; tail -20 "$LOG"; exit 1; }
