#!/usr/bin/env bash
# Build the mod (needs a local Stardew Valley install), run the tests and package dist/.
set -euo pipefail
cd "$(dirname "$0")/.."

dotnet test tests/NpcMeetup.Tests --nologo -v quiet

if [ "${SKIP_MOD_BUILD:-0}" = "1" ]; then
  echo "Skipping mod build (SKIP_MOD_BUILD=1)"
  exit 0
fi

dotnet build NpcMeetup -c Release --nologo -v quiet
scripts/package.sh
