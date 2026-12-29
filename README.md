# NPC Meetup

[![CI](https://github.com/cjber/npc-meetup/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/npc-meetup/actions/workflows/ci.yml)
[![Release](https://github.com/cjber/npc-meetup/actions/workflows/release.yml/badge.svg)](https://github.com/cjber/npc-meetup/actions/workflows/release.yml)

Stand next to a villager in Stardew Valley and press **N** to ask them to meet you at a place, day and time you choose, once or every week. They walk there on the day and wait for you.

![Abigail waiting at the Stardrop Saloon](docs/screenshots/meetup-saloon-evening.png)

*Ask a villager to meet you, and they will be there.*

![Abigail waiting at the town square](docs/screenshots/meetup-town-square.png)

*Abigail waiting at the town square meeting spot at 3:00 pm, with the player beside her and the waiting note at the bottom left.*

## Install

1. Install [SMAPI](https://smapi.io/).
2. Download the release zip from the releases page and unzip it into your `Mods` folder, so you have `Mods/NpcMeetup/`.
3. Start the game through SMAPI.

## Quickstart

1. Stand next to a villager you have at least 2 hearts with and press **N**.
2. Pick a place, then a day, then a time, then whether it is just once or every week.
3. On the day, go to the spot at the meeting time and talk to them.

Press **N** with nobody beside you to see your planned meetups and cancel one.

![Choosing where to meet Clint](docs/screenshots/ask-menu.png)

*The place menu after asking Clint for a meetup, with six meeting places and Never mind.*

![Clint agrees to meet](docs/screenshots/accepted.png)

*Clint agrees to be at the Stardrop Saloon today at 12:00 pm.*

![The planned meetups menu](docs/screenshots/plans-menu.png)

*The planned meetups menu lists Clint at the saloon every week with a streak of 3, and Abigail at the town square, and picking one offers to cancel it.*

## Features

### Places and times

The Stardrop Saloon is open from noon to midnight and the museum from 8am to 6pm. The town square, the beach, the mountain lake and Cindersap Forest are open through the day. The time menu only offers times when the chosen place is open.

### Days

You can pick today, if the meeting is at least an hour away, or any day up to three days ahead. Festival days are left out of the day menu, and so are rainy, stormy or snowy days for the outdoor places (the weather is only known for today and tomorrow). If a planned meetup cannot go ahead on its day, a note says why: the place was removed, the villager is missing or away, it is a festival day, or the weather turned.

### On the day

You get a reminder in the morning. The villager's schedule is rewritten so they leave in time to walk to the spot, wait there for two hours, then go back to where their normal day would have them. If something blocks the route, they are moved to the spot at the meeting time. When they reach the spot and you are somewhere else, a note tells you they are waiting.

![Morning reminders for planned meetups](docs/screenshots/morning-reminder.png)

*Two reminders shown as the day starts in the farmhouse: Clint at the Stardrop Saloon at 12:00 pm and Abigail at the town square at 3:00 pm.*

### Weekly meetups

Choose "Every week" and the villager meets you at the same place and time each week. Keeping one plans the next for seven days later and starts a streak: every week you keep in a row adds 10 more friendship to the reward, up to 50 extra. A rainy, festival or away day skips that week and the series carries on with its streak. Missing one ends it. The planned meetups menu marks weekly ones, with the streak, and cancelling one ends the series.

![Asking Abigail how often to meet](docs/screenshots/weekly-menu.png)

*After the day and time, the villager asks whether to meet just once or every week.*

![A weekly streak note](docs/screenshots/weekly-streak.png)

*Clint and the player in the saloon after a fourth weekly meetup in a row, with the note "Clint: 4 weeks in a row. +30 friendship."*

### Meeting

Talk to them at the spot for +80 friendship. Arriving after the start time still counts while they wait.

![Clint waiting at the Stardrop Saloon](docs/screenshots/meetup-saloon.png)

*Clint greeting you at the Stardrop Saloon at 12:10 pm, ten minutes into the planned meetup.*

### Missing it

If you never come, they lose 50 friendship and a note says they waited. A weekly meetup ends and its streak is lost.

![A missed meetup note](docs/screenshots/missed-meetup.png)

*On the farm at 5:00 pm after missing the 3:00 pm meetup, with the note "Abigail waited for you at the town square, but you never came."*

### Refusals

Villagers decline with a reason: too few hearts, plans already made with you, three meetups already planned, a day too far ahead, a time too soon, a closed place, a festival day, bad weather at an outdoor place, a villager who is away today, or a villager who cannot leave their home area. Krobus, Dwarf, Sandy and Leo are excluded by default.

![Sam turns down the request](docs/screenshots/refused.png)

*Sam, a villager the player has not met properly, declines with "I don't think we know each other well enough for that yet."*

### Console commands

- `meetup_list`: list planned meetups.
- `meetup_ask <npc> <place id> <days ahead> <time> [weekly]`: plan a meetup without the menu, for example `meetup_ask Clint saloon 1 1500 weekly`.
- `meetup_cancel <npc>`: cancel a planned meetup. Cancelling today's meetup puts the villager's schedule back to normal.

Place ids are `saloon`, `square`, `beach`, `lake`, `forest` and `museum`.

## Config

`config.json` is created in the mod folder on first launch. With Generic Mod Config Menu installed, the main settings also appear in its menu and changes apply straight away.

![The NPC Meetup page in Generic Mod Config Menu](docs/screenshots/gmcm-settings.png)

*The NPC Meetup page in Generic Mod Config Menu with the default settings: Enabled on, Ask key N, Avoid bad weather on, Hearts needed 2, Most meetups at once 3, Days ahead 3, Same-day notice 60 minutes, Wait time 120 minutes and Friendship reward 80. The Missed meetup penalty (50) is further down the list.*

- `Enabled` (true): turn the mod on or off.
- `AskKey` (`N`): the key to press.
- `AvoidBadWeather` (true): rain, storms and snow turn down or cancel meetups at outdoor places.
- `MinHearts` (2): hearts needed before a villager agrees.
- `MaxActiveMeetups` (3): most meetups planned at once.
- `MaxDaysAhead` (3): how far ahead you can plan, with 0 meaning today only.
- `MinLeadMinutes` (60): a same-day meetup must be at least this far off.
- `WaitMinutes` (120): how long the villager waits.
- `FriendshipReward` (80) and `MissedPenalty` (50): friendship gained for showing up and lost for not.
- `StreakBonus` (10) and `MaxStreakBonus` (50): extra friendship for each week in a row a weekly meetup is kept, and the most it can add.
- `TimeOptions` (900, 1200, 1500, 1800, 2000): the times in the menu.
- `ExcludedNpcs` (Krobus, Dwarf, Sandy, Leo): villagers who cannot be asked.
- `Places`: each has `Id`, `Name`, `Location`, `X`, `Y`, `Facing`, `OpenFrom`, `OpenTo` and `Outdoors`. Set `Outdoors` to true for a spot outside so bad weather applies to it.

`TimeOptions`, `ExcludedNpcs` and `Places` are edited in `config.json`. Invalid or out-of-range values are corrected when the mod loads, and a bad `AskKey` falls back to `N`. The working ranges are 0 to 10 for `MinHearts`, 1 to 20 for `MaxActiveMeetups`, 0 to 28 for `MaxDaysAhead`, 0 to 1080 for `MinLeadMinutes`, 10 to 600 for `WaitMinutes`, and 0 to 1000 for `FriendshipReward`, `MissedPenalty`, `StreakBonus` and `MaxStreakBonus`. Times must be on the game's ten-minute clock. Removing a place from `Places` also clears saved meetups planned for it when the save loads.

## Languages

The mod is available in English, French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

- Stardew Valley 1.6.15 and SMAPI 4.5.2 or later.
- Single-player and multiplayer. In multiplayer the host plans and cancels meetups and earns the friendship. Farmhands see the planned meetups from the menu and `meetup_list` and get the same reminder, waiting, missed and cancelled notes; asking or cancelling as a farmhand explains that only the host can.
- Generic Mod Config Menu is optional.
- It rewrites a villager's schedule for the day of a meetup, so other mods that replace schedules wholesale on the same day can override the walk. The villager is then moved to the spot at the meeting time.

## Development

The meetup rules (scheduling, travel time, opening hours, refusals, weather) live in `Core/` and are covered by xunit tests that run without a game install:

```sh
SKIP_MOD_BUILD=1 scripts/gate.sh
```

With Stardew Valley installed, `scripts/gate.sh` also builds the mod and packages `dist/npc-meetup.zip`. Building needs the .NET 6 SDK; the tests need .NET 8. The build finds the Steam install automatically, or reads `GamePath` from `stardewvalley.targets`.

`scripts/capture.sh` runs the game on its own display in a fresh new game the capture helper creates, takes every screenshot in `docs/screenshots` and checks that cancelling restores a schedule, bad weather turns down a beach meetup, a kept weekly meetup plans the next week, a rained-off one carries on, a missed meetup lowers friendship and planned meetups survive a save and reload. `python3 scripts/icon.py` redraws the icon.

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/npc-meetup/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)

## Contributing

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md).

## Links

- [Changelog](CHANGELOG.md)
- [Store description](docs/store.md)
- [Third-party credits](THIRD_PARTY.md)
- [License](LICENSE)
