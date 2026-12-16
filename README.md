# NPC Meetup

[![CI](https://github.com/cjber/npc-meetup/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/npc-meetup/actions/workflows/ci.yml)
[![Release](https://github.com/cjber/npc-meetup/actions/workflows/release.yml/badge.svg)](https://github.com/cjber/npc-meetup/actions/workflows/release.yml)

Ask a villager in Stardew Valley to meet you at a place, day and time you choose. They walk there, wait for you, and have something to say when you arrive.

![Clint waiting at the Stardrop Saloon](docs/screenshots/meetup-saloon.png)

*Clint at the Stardrop Saloon after you arrive for a planned meetup.*

## Compatibility

- Stardew Valley 1.6.15
- SMAPI 4.5.2 or later
- Single-player and multiplayer. In multiplayer the host plans meetups; farmhands who try to ask see a note that only the host can.

## Install

1. Install [SMAPI](https://smapi.io/).
2. Download the release zip from the releases page and unzip it into your `Mods` folder, so you have `Mods/NpcMeetup/`.
3. Start the game through SMAPI.

## Quickstart

1. Stand next to a villager you have at least 2 hearts with and press **N**.
2. Pick a place, then a day, then a time.
3. On the day, go to the spot at the meeting time and talk to them.

![Choosing where to meet Clint](docs/screenshots/ask-menu.png)

*Choosing a meeting place.*

![Clint agrees to meet](docs/screenshots/accepted.png)

*Clint confirming the day, place and time.*

![Morning reminder and missed meetup note](docs/screenshots/morning-reminder.png)

*The morning reminder, beside a note from a meetup you missed.*

## Features

### Places and times

The Stardrop Saloon is open from noon to midnight and the museum from 8am to 6pm. The town square, the beach, the mountain lake and Cindersap Forest are open through the day. The time menu only offers times when the chosen place is open.

### Days

You can pick today, if the meeting is at least an hour away, or any day up to three days ahead. Villagers turn down festival days.

### On the day

You get a reminder in the morning. The villager's schedule is rewritten so they leave in time to walk to the spot, wait there for two hours, then go back to where their normal day would have them. If something blocks the route, they are moved to the spot at the meeting time.

### Meeting

Talk to them at the spot for +80 friendship. Arriving after the start time still counts while they wait.

![Meeting Clint in town](docs/screenshots/town-square.png)

*Meeting Clint in town at 3:10pm.*

### Missing it

If you never come, they lose 50 friendship and a note says they waited.

### Refusals

Villagers decline with a reason: too few hearts, plans already made with you, three meetups already planned, a day too far ahead, a time too soon, a closed place, a festival day, or a villager who cannot leave their home area. Krobus, Dwarf, Sandy and Leo are excluded by default.

### Console commands

| Command | What it does |
| --- | --- |
| `meetup_list` | List planned meetups. |
| `meetup_ask <npc> <place id> <days ahead> <time>` | Plan a meetup without the menu, for example `meetup_ask Clint saloon 1 1500`. |
| `meetup_cancel <npc>` | Cancel a planned meetup. |

Place ids are `saloon`, `square`, `beach`, `lake`, `forest` and `museum`.

### Config

`config.json` is created in the mod folder on first launch.

| Setting | Default | Meaning |
| --- | --- | --- |
| `Enabled` | `true` | Turn the mod on or off. |
| `AskKey` | `N` | Key to press next to a villager. |
| `MinHearts` | `2` | Hearts needed before a villager agrees. |
| `MaxActiveMeetups` | `3` | Most meetups planned at once. |
| `MaxDaysAhead` | `3` | How far ahead you can plan (0 is today only). |
| `MinLeadMinutes` | `60` | A same-day meetup must be at least this far off. |
| `WaitMinutes` | `120` | How long the villager waits. |
| `FriendshipReward` | `80` | Friendship for showing up. |
| `MissedPenalty` | `50` | Friendship lost for not showing up. |
| `TimeOptions` | `900, 1200, 1500, 1800, 2000` | Times offered in the menu. |
| `ExcludedNpcs` | `Krobus, Dwarf, Sandy, Leo` | Villagers who cannot be asked. |
| `Places` | Six places above | Each has `Id`, `Name`, `Location`, `X`, `Y`, `Facing`, `OpenFrom`, `OpenTo`. |

## Development

The meetup rules (scheduling, travel time, opening hours, refusals) live in `Core/` and are covered by xunit tests that run without a game install:

```sh
SKIP_MOD_BUILD=1 scripts/gate.sh
```

With Stardew Valley installed, `scripts/gate.sh` also builds the mod and packages `dist/npc-meetup.zip`. Building needs the .NET 6 SDK; the tests need .NET 8. The build finds the Steam install automatically, or reads `GamePath` from `stardewvalley.targets`.

## Contributing

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md).

## Links

- [Changelog](CHANGELOG.md)
- [Store description](docs/store.md)
- [License](LICENSE)
