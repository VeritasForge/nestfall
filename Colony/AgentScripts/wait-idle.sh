#!/bin/bash
# 에디터가 재생 중이면(Jay가 플레이 중) 끝날 때까지 기다린다. 재생 중에 다시 컴파일하거나 길 찾기 지도를 굽거나
# 검사를 돌리면 그 판이 망가진다. 다른 도구 스크립트가 맨 앞에서 부른다. 사용: AgentScripts/wait-idle.sh
export PATH="$HOME/.unity/bin:$PATH"
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
SAID=""
while true; do
  R=$(unity command script eval --project-path "$PROJECT" -- --code 'return UnityEditor.EditorApplication.isPlaying;' 2>/dev/null | tail -1)
  case "$R" in
    [Tt]rue)
      [ -z "$SAID" ] && { echo "에디터가 재생 중이라 끝날 때까지 기다린다" >&2; SAID=1; }
      perl -e 'select(undef,undef,undef,5)' ;;
    *) break ;;
  esac
done
