# NPC Meetup

[![CI](https://github.com/cjber/npc-meetup/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/npc-meetup/actions/workflows/ci.yml)

A Stardew Valley mod that lets you ask a villager to meet you at a place, day and time you choose. Ask Clint to meet you at the saloon tomorrow at 3pm, and on the day he walks there, waits for you, and is glad to see you when you show up.

![Clint waiting at the Stardrop Saloon](docs/screenshots/meetup-saloon.png)

## Prerequisites

- Stardew Valley 1.6.15
- [SMAPI](https://smapi.io/) 4.5.2 or later

## Install

1. Install SMAPI.
2. Download the release zip and unzip it into your `Mods` folder, so you have `Mods/NpcMeetup/`.
3. Start the game through SMAPI.

## Quickstart

1. Stand next to a villager you have at least 2 hearts with and press **N**.
2. Pick a place, then a day, then a time.
3. Go to that place at that time and talk to them.

| Ask | Accepted | Reminder |
| --- | --- | --- |
| ![Place menu](docs/screenshots/ask-menu.png) | ![Clint agrees](docs/screenshots/accepted.png) | ![Morning reminder](docs/screenshots/morning-reminder.png) |

## Usage

- **Places:** the Stardrop Saloon (noon to midnight), the town square, the beach, the mountain lake, Cindersap Forest and the museum (8am to 6pm). Only times when the place is open are offered.
- **Days:** today (at least an hour from now, so they can get there) or up to three days ahead. Festival days are refused.
- **On the day:** you get a reminder in the morning. The villager's schedule is rewritten so they leave in time to walk to the spot, wait there for two hours, then return to where their normal day would have them. If something blocks the route, they are moved to the spot at the meeting time.
- **Meeting:** talk to them at the spot for +80 friendship. Arriving after the start time still counts while they wait.
- **Missing it:** if you never come, they lose 50 friendship and tell you about it the next morning.
- **Refusals:** villagers say why they decline: too few hearts, plans already made with you, too many meetups at once (3), too soon, too far ahead, or the place is closed.
- **Multiplayer:** the host plans meetups; farmhands see a note that only the host can.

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
| `Places` | six places above | Each has `Id`, `Name`, `Location`, `X`, `Y`, `Facing`, `OpenFrom`, `OpenTo`. |

## Tests

The meetup rules (scheduling, travel time, opening hours, refusals) live in `Core/` and are covered by xunit tests that run without a game install:

```sh
SKIP_MOD_BUILD=1 scripts/gate.sh
```

With Stardew Valley installed, `scripts/gate.sh` also builds the mod and packages `dist/npc-meetup.zip`.

## Links

- [Changelog](CHANGELOG.md)
- [CurseForge description](docs/curseforge.md)
- [License](LICENSE)
