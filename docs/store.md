# NPC Meetup

Ask a villager in Stardew Valley to meet you at a place, day and time you choose. They walk there, wait for you, and have something to say when you arrive.

Works with Stardew Valley 1.6.15 on SMAPI 4.5.2 or later.

![Clint at the Stardrop Saloon](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/meetup-saloon.png)

*Clint at the Stardrop Saloon after you arrive for a planned meetup.*

## How it works

1. Stand next to a villager you have at least 2 hearts with and press **N**.
2. Pick a place, a day and a time.
3. On the day you get a morning reminder. The villager leaves in time to walk to the spot, waits there for two hours, then goes back to their normal day.
4. Talk to them at the spot for +80 friendship. If you never come, they lose 50 friendship.

![Choosing a meeting place](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/ask-menu.png)

*Choosing a meeting place.*

![Clint agrees to meet](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/accepted.png)

*Clint confirming the day, place and time.*

![Morning reminder and missed meetup note](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/morning-reminder.png)

*The morning reminder, beside a note from a meetup you missed.*

![Meeting Clint in town](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/town-square.png)

*Meeting Clint in town at 3:10pm.*

## Places and days

The meeting places are the Stardrop Saloon (noon to midnight), the town square, the beach, the mountain lake, Cindersap Forest and the museum (8am to 6pm). The time menu only offers times when the chosen place is open.

You can pick today, if the meeting is at least an hour away, or any day up to three days ahead. Villagers turn down festival days and say why: too few hearts, plans already made with you, three meetups already planned, a day too far ahead, a time too soon, a closed place, or a villager who cannot leave their home area. Krobus, Dwarf, Sandy and Leo are excluded by default.

## Install

1. Install [SMAPI](https://smapi.io/).
2. Unzip the release into your `Mods` folder, so you have `Mods/NpcMeetup/`.
3. Start the game through SMAPI.

## Config

`config.json` is created in the mod folder on first launch:

- `Enabled` (true), `AskKey` (`N`), `MinHearts` (2), `MaxActiveMeetups` (3), `MaxDaysAhead` (3), `MinLeadMinutes` (60)
- `WaitMinutes` (120), `FriendshipReward` (80), `MissedPenalty` (50)
- `TimeOptions`, `ExcludedNpcs` and `Places` (add your own spots with a location name and tile)

## Console commands

- `meetup_list`: list planned meetups
- `meetup_ask <npc> <place id> <days ahead> <time>`: plan one directly, for example `meetup_ask Clint saloon 1 1500`
- `meetup_cancel <npc>`: cancel one

## Multiplayer

The host plans meetups. Farmhands who try to ask see a note that only the host can.

Source and issues: https://github.com/cjber/npc-meetup
