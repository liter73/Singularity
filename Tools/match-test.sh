#!/usr/bin/env bash
# Several real copies of the game play one match with each other over real connections, see Game/Evening.cs.
# Usage: GODOT=/path/to/godot-dotnet Tools/match-test.sh [people]
# Build Game/Singularity.csproj first. Logs go to $LOGS (default: a temporary folder).
set -uo pipefail
cd "$(dirname "$0")/.."

godot=${GODOT:-godot}
people=${1:-4}
logs=${LOGS:-$(mktemp -d)}
mkdir -p "$logs"
logs=$(cd "$logs" && pwd)
place=$(mktemp -d)
export SINGULARITY_SANDBOX=isolated

copy() { # seat, then "back" for a copy that is started again after its death
  XDG_DATA_HOME=$place/home$1 timeout 300 xvfb-run -a -s "-screen 0 1600x836x24" \
    "$godot" --path Game --rendering-driver opengl3 --audio-driver Dummy \
    -- preview evening "$1" "$people" "$place" ${2:-} >>"$logs/copy-$1.log" 2>&1
}
seat() {
  copy "$1" && return 0
  # The first host and the last guest are meant to die once, the host then once more.
  if [ "$1" = 0 ] || [ "$1" = $((people - 1)) ]; then
    grep -q "Failed" "$place/log.$1" 2>/dev/null && return 1
    copy "$1" back && return 0
    [ "$1" = 0 ] && ! grep -q "Failed" "$place/log.0"
  else
    return 1
  fi
}

rm -f "$logs"/copy-*.log
running=()
for ((i = 0; i < people; i++)); do seat "$i" & running+=($!); sleep 1; done
bad=0
for one in "${running[@]}"; do wait "$one" || bad=1; done
cp "$place"/log.* "$place"/months.* "$logs"/ 2>/dev/null

# Every month has to look the same on every computer that has seen it.
sort -u "$place"/months.* | awk '{seen[$1]++} END{for(m in seen){if(seen[m]>1){print "Month " m " differs"; bad=1}; n++} print n " months compared"; exit bad||n<10}' || bad=1
rm -rf "$place"
if [ "$bad" = 0 ]; then
  echo "OK    an evening of $people copies"
else
  echo "FAIL  an evening of $people copies. Logs: $logs"
  tail -n 5 "$logs"/log.*
  exit 1
fi
