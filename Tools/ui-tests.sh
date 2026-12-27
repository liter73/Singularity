#!/usr/bin/env bash
# Runs the built-in UI scenarios on a virtual display.
# Usage: GODOT=/path/to/godot-dotnet Tools/ui-tests.sh [scenario...]
# Build Game/Singularity.csproj first. Logs go to $LOGS (default: a temporary folder).
set -uo pipefail
cd "$(dirname "$0")/.."

godot=${GODOT:-godot}
logs=${LOGS:-$(mktemp -d)}
mkdir -p "$logs"
logs=$(cd "$logs" && pwd)
scenarios=("$@")
if [ ${#scenarios[@]} -eq 0 ]; then
  scenarios=(start-test studio-test tabs-test sound-test theme-test net-test)
fi

export SINGULARITY_SANDBOX=isolated
failed=()
for name in "${scenarios[@]}"; do
  # A separate data folder keeps scenarios from reading each other's saves.
  data=$(mktemp -d)
  # An unknown name falls through to the preview screenshot and exits with 0.
  LAB_SHOT=$data/preview.png XDG_DATA_HOME=$data timeout 240 xvfb-run -a -s "-screen 0 1600x836x24" \
    "$godot" --path Game --rendering-driver opengl3 --audio-driver Dummy \
    -- preview "$name" >"$logs/$name.log" 2>&1
  code=$?
  [ -e "$data/preview.png" ] && code="no such scenario"
  # A screen that breaks while it is drawn does not stop the scenario by itself.
  [ "$code" = 0 ] && grep -q "Exception: " "$logs/$name.log" && code="an exception"
  rm -rf "$data"
  if [ "$code" = 0 ]; then
    echo "OK    $name"
  else
    echo "FAIL  $name (exit: $code)"
    tail -n 20 "$logs/$name.log"
    failed+=("$name")
  fi
done

if [ ${#failed[@]} -gt 0 ]; then
  echo "Failed: ${failed[*]}. Logs: $logs"
  exit 1
fi
echo "All ${#scenarios[@]} UI scenarios passed"
