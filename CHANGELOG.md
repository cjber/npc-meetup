# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.2.0] - 2026-12-30

### Added

- Machine translations for French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish.
- The default meeting places have English names in `config.json` and appear in your language in the game. Custom names appear as written.

### Fixed

- Villagers meeting at the same place at overlapping times wait side by side instead of on one tile, and the one under the cursor is the one you meet.
- A farmhand with no planned meetups is told that only the host can plan them, instead of being asked to talk to a villager.
- Pressing the ask key next to a villager who cannot agree (too few hearts, plans already made, too many plans, or excluded) now says so at once instead of after four menus.

## [1.1.0] - 2026-12-18

### Added

- Weekly meetups: after the time menu, choose "Every week" and the villager meets you at the same place and time each week. Each kept week in a row adds a friendship bonus (`StreakBonus`, `MaxStreakBonus`), a rainy, festival or away day skips a week without ending the series, and missing one ends it. `meetup_ask` takes an optional `weekly`.
- Press the ask key with no villager nearby to see your planned meetups and cancel one from the menu.
- A note appears when a villager reaches the meeting spot and you are somewhere else.
- Rain, storms and snow turn down or cancel meetups at outdoor places (the town square, beach, mountain lake and Cindersap Forest) and leave those days out of the day menu. The new `AvoidBadWeather` setting turns this off, and a custom place opts in with `"Outdoors": true`.
- Generic Mod Config Menu support for the enabled toggle, ask key, hearts, limits, wait and notice times and friendship values. Changes apply straight away.
- Invalid or out-of-range values in `config.json` are corrected when the mod loads, and a bad `AskKey` falls back to `N` instead of stopping the mod.
- Festival days are left out of the day menu when you plan a meetup.
- A same-day villager who is away turns down the request with a reason.
- In multiplayer, farmhands get the same reminder, missed and cancelled notes as the host and can list planned meetups with `meetup_list`.

### Changed

- Turning `Enabled` off in `config.json` now stops all meetup reminders, schedules and penalties, not only asks.
- New icon: a single pixel-art calendar with one day marked.

### Fixed

- Existing `config.json` files without an `Outdoors` value keep the default outdoor places outdoors, so bad-weather handling applies to them too.
- The default town square meeting spot is on the town square paving instead of beside the saloon.
- Stale, malformed or duplicate meetups in a save are cleaned up on load, and meetups for a removed place are cleared instead of blocking new asks.
- Cancelled meetups now say why: a removed place, a missing or away villager, or a festival day. A same-day ask no longer shows an accepted reply if the meetup could not be set up.
- `meetup_cancel` on a meetup for today now puts the villager's schedule back and returns them to their normal day instead of leaving them heading to the cancelled spot.
- Generic Mod Config Menu now registers the NPC Meetup page, so its settings open in game.

## [1.0.0]

### Added

- Press N next to a villager to ask them to meet you: pick a place, a day (today up to three days ahead) and a time.
- Six default meeting places: the Stardrop Saloon, the town square, the beach, the mountain lake, Cindersap Forest and the museum, with opening hours for the saloon and museum.
- The villager's schedule for that day is rewritten so they walk to the spot in time, wait two hours, then pick up their day where it would have been.
- Talking to them at the spot gives a friendship bonus; standing them up costs friendship.
- Villagers decline with a reason: too few hearts, festival days, plans already made, too many meetups, too soon, or the place is closed.
- Console commands `meetup_list`, `meetup_ask` and `meetup_cancel`.
- Config for the key, heart requirement, limits, wait time, rewards, time options, excluded villagers and meeting places.
