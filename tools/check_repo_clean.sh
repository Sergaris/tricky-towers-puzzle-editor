#!/usr/bin/env bash
# Fails if tracked files include game assemblies / decompiled code.  Usage: tools/check_repo_clean.sh [--public]
set -euo pipefail
cd "$(dirname "$0")/.."
PUBLIC=0; [ "${1:-}" = "--public" ] && PUBLIC=1
bad=0
while IFS= read -r f; do
  case "$f" in
    lib/ref/*.dll) [ $PUBLIC = 1 ] && { echo "FORBIDDEN in public: $f"; bad=1; } ;;
    *.dll|*.exe|*.pdb|*.mdb) echo "FORBIDDEN binary: $f"; bad=1 ;;
    docs/GAME_API.md) [ $PUBLIC = 1 ] && { echo "FORBIDDEN in public: $f"; bad=1; } ;;
  esac
done < <(git ls-files)
if git ls-files | grep -E '\.cs$' | xargs -r grep -lE '^public class (EndlessPuzzleGameMode|PuzzleObstaclePositionGenerator|SpawnPuzzleObstacleEffect)\b' ; then
  echo "FORBIDDEN: looks like decompiled game source"; bad=1; fi
if [ $bad = 0 ]; then echo "repo clean ($([ $PUBLIC = 1 ] && echo public || echo private) rules)"; fi
exit $bad
