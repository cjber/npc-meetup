#!/usr/bin/env bash
# Package the built mod as dist/npc-meetup.zip.
set -euo pipefail
cd "$(dirname "$0")/.."

out=NpcMeetup/bin/Release/net6.0
stage=dist/stage/NpcMeetup
rm -rf dist/stage
mkdir -p "$stage"
cp "$out/NpcMeetup.dll" NpcMeetup/manifest.json "$stage/"
cp -r NpcMeetup/i18n "$stage/"
rm -f dist/npc-meetup.zip
(cd dist/stage && zip -qr ../npc-meetup.zip NpcMeetup)
rm -rf dist/stage
echo "Packaged dist/npc-meetup.zip"
