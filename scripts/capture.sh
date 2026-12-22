#!/usr/bin/env bash
# Rebuild docs/screenshots from a real game session on Xvfb.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -z "${NM_CAPTURE_XVFB:-}" ]; then
  exec xvfb-run -n $((300 + RANDOM % 600)) -a -s "-screen 0 ${NM_CAPTURE_SCREEN:-1600x900x24}" env NM_CAPTURE_XVFB=1 SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null "$0" "$@"
fi

GAME_PATH="${GAME_PATH:-$HOME/.local/share/Steam/steamapps/common/Stardew Valley}"
if [ -x "$HOME/.dotnet/dotnet" ] && ! command -v dotnet >/dev/null 2>&1; then
  export PATH="$HOME/.dotnet:$PATH"
fi
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME}"
DOTNET="$(command -v dotnet)"

if [ ! -x "$GAME_PATH/StardewModdingAPI" ]; then
  echo "Stardew Valley with SMAPI not found at '$GAME_PATH' (set GAME_PATH)." >&2
  exit 1
fi

CACHE="$PWD/.cache"
MODS="$CACHE/mods"
DATA="$CACHE/sdv-data"
GMCM="$CACHE/gmcm/GenericModConfigMenu"
SHOTS="$CACHE/capture-shots"
LOG="$CACHE/capture.log"
FIFO="$CACHE/capture-stdin"
SHOT_NAMES="meetup-saloon-evening meetup-town-square ask-menu weekly-menu accepted plans-menu morning-reminder meetup-saloon weekly-streak refused gmcm-settings"

if [ -d "$GAME_PATH/Mods/GenericModConfigMenu" ] && [ -f "$GAME_PATH/Mods/GenericModConfigMenu/GenericModConfigMenu.dll" ]; then
  rm -rf "$GMCM"
  mkdir -p "$GMCM"
  cp -a "$GAME_PATH/Mods/GenericModConfigMenu/." "$GMCM/"
elif [ ! -f "$GMCM/GenericModConfigMenu.dll" ]; then
  GMCM_COMMIT="c1f7c3f8d8ce6e4d79425ab97ac011008883553d"
  GMCM_SRC="$CACHE/gmcm-src"
  rm -rf "$GMCM_SRC" "$GMCM"
  mkdir -p "$GMCM_SRC" "$GMCM"
  git -C "$GMCM_SRC" init -q
  git -C "$GMCM_SRC" remote add origin https://github.com/spacechase0/StardewValleyMods.git
  git -C "$GMCM_SRC" fetch -q --depth 1 origin "$GMCM_COMMIT"
  git -C "$GMCM_SRC" checkout -q FETCH_HEAD
  (cd "$GMCM_SRC/shared" && ln -sfn APIs SpaceShared.Mods/apis && ln -sfn UI SpaceShared.Mods/ui && ln -sfn ContentAssets SpaceShared.SourceGen/contentassets && ln -sfn Content SpaceShared.SourceGen/content)
  "$DOTNET" build "$GMCM_SRC/framework/GenericModConfigMenu/GenericModConfigMenu.csproj" -c Release --nologo -v q -clp:ErrorsOnly \
    -p:GamePath="$GAME_PATH" -p:SolutionDir="$GMCM_SRC/"
  cp "$GMCM_SRC/framework/GenericModConfigMenu/manifest.json" \
    "$GMCM_SRC/framework/GenericModConfigMenu/bin/Release/GenericModConfigMenu.dll" \
    "$GMCM/"
  cp -a "$GMCM_SRC/framework/GenericModConfigMenu/i18n" "$GMCM_SRC/framework/GenericModConfigMenu/assets" "$GMCM/"
fi

"$DOTNET" build NpcMeetup -c Release --nologo -v q -p:GamePath="$GAME_PATH"
"$DOTNET" build tests/capture/NpcMeetup.Capture -c Release --nologo -v q -p:GamePath="$GAME_PATH"

rm -rf "$MODS" "$DATA" "$SHOTS"
mkdir -p "$MODS/NpcMeetup" "$MODS/NpcMeetupCapture" "$MODS/GenericModConfigMenu" \
  "$DATA/StardewValley" "$SHOTS"
cp NpcMeetup/bin/Release/net6.0/NpcMeetup.dll NpcMeetup/manifest.json "$MODS/NpcMeetup/"
cp -a NpcMeetup/i18n "$MODS/NpcMeetup/"
cp tests/capture/NpcMeetup.Capture/bin/Release/net6.0/NpcMeetupCapture.dll \
  tests/capture/NpcMeetup.Capture/manifest.json "$MODS/NpcMeetupCapture/"
cp -a "$GMCM/." "$MODS/GenericModConfigMenu/"

rm -f "$LOG" "$FIFO"
mkfifo "$FIFO"

export XDG_CONFIG_HOME="$DATA"
export NM_CAPTURE_OUT="$SHOTS"

setsid "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$FIFO" > "$LOG" 2>&1 &
pid=$!
exec 3>"$FIFO"
cleanup() {
  exec 3>&- 2>/dev/null || true
  if kill -0 "$pid" 2>/dev/null; then
    kill -TERM -- "-$pid" 2>/dev/null || true
    sleep 1
    kill -KILL -- "-$pid" 2>/dev/null || true
  fi
  rm -f "$FIFO"
}
trap cleanup EXIT INT TERM

win=""
for _ in $(seq 1 60); do
  candidate=$(xdotool search --onlyvisible --name 'Stardew Valley' 2>/dev/null | head -1 || true)
  if [ -n "$candidate" ] \
    && xdotool windowmove "$candidate" 0 0 2>/dev/null \
    && xdotool windowsize "$candidate" 1600 900 2>/dev/null; then
    win="$candidate"
    break
  fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done
if [ -z "$win" ]; then
  echo "capture: game window did not appear" >&2
  tail -40 "$LOG" >&2
  exit 1
fi
xdotool windowfocus "$win" 2>/dev/null || true
sleep 2
xdotool mousemove 400 2 2>/dev/null || true
sleep 1

resized=""
for _ in $(seq 1 240); do
  if grep -q "capture complete" "$LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  # A resize sent before the game listens for it is lost, and asking for the same size again is a
  # no-op, so change the size and back once the game is running.
  if [ -z "$resized" ] && grep -q "creating a new world" "$LOG" 2>/dev/null; then
    xdotool windowsize "$win" 1599 900 2>/dev/null || true
    sleep 1
    xdotool windowsize "$win" 1600 900 2>/dev/null || true
    resized=1
  fi
  sleep 1
done

# The console log carries no level, so mod errors are read from SMAPI's own log.
SMAPI_LOG="$DATA/StardewValley/ErrorLogs/SMAPI-latest.txt"
if grep -E '^\[[0-9:]+ (ERROR|ALERT) +NPC Meetup( Capture)?\]' "$SMAPI_LOG" || grep -E '\[NPC Meetup Capture\].*(failed|Exception)' "$LOG"; then
  echo "capture: SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "capture complete" "$LOG"; then
  echo "capture: game did not finish the capture sequence" >&2
  tail -60 "$LOG" >&2
  exit 1
fi
for shot in $SHOT_NAMES; do
  if [ ! -f "$SHOTS/$shot.png" ]; then
    echo "capture: missing $shot.png" >&2
    exit 1
  fi
done

mkdir -p docs/screenshots
for shot in $SHOT_NAMES; do
  cp "$SHOTS/$shot.png" docs/screenshots/
done
echo "Captured docs/screenshots"
