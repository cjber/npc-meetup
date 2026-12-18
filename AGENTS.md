# AGENTS.md

SMAPI mod for Stardew Valley 1.6.15 (SMAPI 4.5.2, C#, .NET 6) that lets the player ask a villager to meet them at a chosen place, day and time.

## Commands

- Setup: `dotnet restore tests/NpcMeetup.Tests`
- Gate (tests, build mod, package `dist/npc-meetup.zip`, needs a local Stardew Valley install): `scripts/gate.sh`
- Capture (runs the game headless in a fresh new game the capture helper creates (no save files), remakes `docs/screenshots` and runs the in-game checks): `scripts/capture.sh`. Icon: `python3 scripts/icon.py`
- Tests only (no game install needed): `SKIP_MOD_BUILD=1 scripts/gate.sh`
- Release: push a signed `vX.Y.Z` tag on `main` whose version matches `NpcMeetup/manifest.json` and `NpcMeetup/NpcMeetup.csproj`; `release.yml` publishes the GitHub release from `CHANGELOG.md`, then attach `dist/npc-meetup.zip` built by the gate with `gh release upload`.

## Conventions

- `Core/` holds game-independent meetup rules and is compiled into both the mod and the tests. Keep game types out of it.
- Player-facing text lives in `NpcMeetup/i18n/default.json`.
- The build finds the Steam install automatically; set `GamePath` in `stardewvalley.targets` for a different location.
- No em or en dashes in any text.

## Standards

- `repo-standards`
- `game-mod`
- `stardew-mod`

## Waivers

- MOD-15: the game DLLs cannot be fetched in CI; scripts/gate.sh builds and packages locally.
