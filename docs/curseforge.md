# NPC Meetup

Ask a villager to meet you at a place, day and time you choose. Ask Clint to meet you at the saloon tomorrow at 3pm, and on the day he walks there, waits for you, and is glad to see you when you show up.

Works with Stardew Valley 1.6.15 on SMAPI 4.5.2.

![Clint waiting at the Stardrop Saloon](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/meetup-saloon.png)

## How it works

1. Stand next to a villager you have at least 2 hearts with and press **N**.
2. Pick a place, a day (today or up to three days ahead) and a time.
3. On the day you get a reminder. The villager walks to the spot, waits for two hours, then goes back to their normal day.
4. Talk to them there for a friendship bonus. Stand them up and they will be hurt.

![Choosing a place](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/ask-menu.png)

![Clint agrees to meet](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/accepted.png)

Places: the Stardrop Saloon (noon to midnight), the town square, the beach, the mountain lake, Cindersap Forest and the museum (8am to 6pm). Villagers turn you down with a reason when the place is closed, it is a festival day, you are not close enough yet, or they already have plans with you.

## Install

1. Install [SMAPI](https://smapi.io/).
2. Unzip the download into your `Mods` folder.
3. Start the game through SMAPI.

## Config

Edit `config.json` in the mod folder (created on first launch):

- `AskKey` (default `N`), `MinHearts` (2), `MaxActiveMeetups` (3), `MaxDaysAhead` (3)
- `WaitMinutes` (120), `FriendshipReward` (80), `MissedPenalty` (50)
- `TimeOptions`, `ExcludedNpcs` and `Places` (add your own spots with a location name and tile)

## Console commands

- `meetup_list`: list planned meetups
- `meetup_ask <npc> <place id> <days ahead> <time>`: plan one directly, for example `meetup_ask Clint saloon 1 1500`
- `meetup_cancel <npc>`: cancel one

## Multiplayer

The host plans meetups. Farmhands see a note that only the host can.

Source and issues: https://github.com/cjber/npc-meetup
