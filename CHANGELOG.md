# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Changed

- Turning `Enabled` off in `config.json` now stops all meetup reminders, schedules and penalties, not only asks.

## [1.0.0]

### Added

- Press N next to a villager to ask them to meet you: pick a place, a day (today up to three days ahead) and a time.
- Six default meeting places: the Stardrop Saloon, the town square, the beach, the mountain lake, Cindersap Forest and the museum, with opening hours for the saloon and museum.
- The villager's schedule for that day is rewritten so they walk to the spot in time, wait two hours, then pick up their day where it would have been.
- Talking to them at the spot gives a friendship bonus; standing them up costs friendship.
- Villagers decline with a reason: too few hearts, festival days, plans already made, too many meetups, too soon, or the place is closed.
- Console commands `meetup_list`, `meetup_ask` and `meetup_cancel`.
- Config for the key, heart requirement, limits, wait time, rewards, time options, excluded villagers and meeting places.
