# NPC Meetup

Stand next to a villager in Stardew Valley and press N to ask them to meet you at a place, day and time you choose. They walk there on the day and wait for you.

Works with Stardew Valley 1.6.15 on SMAPI 4.5.2 or later.

![Abigail waiting at the Stardrop Saloon](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/meetup-saloon-evening.png)

*Ask a villager to meet you, and they will be there.*

![Abigail waiting at the town square](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/meetup-town-square.png)

*Abigail waiting at the town square meeting spot at 3:00 pm, with the player beside her and the waiting note at the bottom left.*

## How it works

1. Stand next to a villager you have at least 2 hearts with and press **N**.
2. Pick a place, a day and a time.
3. On the day you get a morning reminder. The villager leaves in time to walk to the spot, waits there for two hours, then goes back to their normal day.
4. Talk to them at the spot for +80 friendship. If you never come, they lose 50 friendship.

Press **N** with nobody beside you to see your planned meetups and cancel one.

![Choosing where to meet Clint](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/ask-menu.png)

*The place menu after asking Clint for a meetup, with six meeting places and Never mind.*

![Clint agrees to meet](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/accepted.png)

*Clint agrees to be at the Stardrop Saloon today at 12:00 pm.*

![The planned meetups menu](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/plans-menu.png)

*Pressing N with nobody beside you lists Clint at the saloon and Abigail at the town square, and picking one offers to cancel it.*

![Morning reminders for planned meetups](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/morning-reminder.png)

*Two reminders shown as the day starts in the farmhouse: Clint at the Stardrop Saloon at 12:00 pm and Abigail at the town square at 3:00 pm.*

![Clint waiting at the Stardrop Saloon](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/meetup-saloon.png)

*Clint greeting you at the Stardrop Saloon at 12:10 pm, ten minutes into the planned meetup.*

## Places, days and weather

The meeting places are the Stardrop Saloon (noon to midnight), the town square, the beach, the mountain lake, Cindersap Forest and the museum (8am to 6pm). The time menu only offers times when the chosen place is open.

You can pick today, if the meeting is at least an hour away, or any day up to three days ahead. Festival days are left out of the day menu, and so are rainy, stormy or snowy days for the outdoor places, as far as the forecast is known. A meetup that cannot go ahead on its day is cancelled with a note saying why. When the villager reaches the spot and you are elsewhere, a note says they are waiting.

Villagers turn down requests with a reason when needed: too few hearts, plans already made with you, three meetups already planned, a day too far ahead, a time too soon, a closed place, bad weather at an outdoor place, a villager who is away today, or a villager who cannot leave their home area. Krobus, Dwarf, Sandy and Leo are excluded by default.

![Sam turns down the request](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/refused.png)

*Sam, a villager the player has not met properly, declines with "I don't think we know each other well enough for that yet."*

## Install

1. Install [SMAPI](https://smapi.io/).
2. Unzip the release into your `Mods` folder, so you have `Mods/NpcMeetup/`.
3. Start the game through SMAPI.

## Config

`config.json` is created in the mod folder on first launch:

- `Enabled` (true), `AskKey` (`N`), `AvoidBadWeather` (true), `MinHearts` (2), `MaxActiveMeetups` (3), `MaxDaysAhead` (3), `MinLeadMinutes` (60)
- `WaitMinutes` (120), `FriendshipReward` (80), `MissedPenalty` (50)
- `TimeOptions`, `ExcludedNpcs` and `Places` (add your own spots with a location name and tile, and set `Outdoors` for a spot outside)

With Generic Mod Config Menu installed, the mod adds its main settings to the in-game config menu and changes apply straight away. Invalid values in `config.json` are corrected when the mod loads, and removing a place clears saved meetups for it.

![The NPC Meetup page in Generic Mod Config Menu](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/gmcm-settings.png)

*The NPC Meetup page in Generic Mod Config Menu with the default settings: Enabled on, Ask key N, Avoid bad weather on, Hearts needed 2, Most meetups at once 3, Days ahead 3, Same-day notice 60 minutes, Wait time 120 minutes and Friendship reward 80. The Missed meetup penalty (50) is further down the list.*

## Console commands

- `meetup_list`: list planned meetups
- `meetup_ask <npc> <place id> <days ahead> <time>`: plan one directly, for example `meetup_ask Clint saloon 1 1500`
- `meetup_cancel <npc>`: cancel one. Cancelling today's meetup returns the villager to their normal day.

## Multiplayer

The host plans and cancels meetups and earns the friendship. Farmhands can see planned meetups from the menu and `meetup_list` and get the same reminder, waiting, missed and cancelled notes. Asking or cancelling as a farmhand explains that only the host can.

Source and issues: https://github.com/cjber/npc-meetup
