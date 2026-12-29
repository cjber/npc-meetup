[![Source on GitHub](https://img.shields.io/badge/source-GitHub-181717?logo=github)](https://github.com/cjber/npc-meetup) [![Discord](https://img.shields.io/badge/help-Discord-5865F2?logo=discord&logoColor=white)](https://discord.gg/FpHugGxRJY)

Stand next to a villager in Stardew Valley and press N to ask them to meet you at a place, day and time you choose, once or every week. They walk there on the day and wait for you.

![Abigail waiting at the Stardrop Saloon](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/meetup-saloon-evening.png)

*Ask a villager to meet you, and they will be there.*

## Ask a villager to meet you

Stand next to a villager you have at least 2 hearts with and press N. Pick a place, a day up to three days ahead and a time. The time menu only offers times when the place is open, and rainy or festival days are left out.

![Choosing where to meet Clint](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/ask-menu.png)

*The place menu after asking Clint for a meetup, with six meeting places and Never mind.*

![Clint agrees to meet](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/accepted.png)

*Clint agrees to be at the Stardrop Saloon today at 12:00 pm, and every week after that.*

## Meet every week

Choose "Every week" and the villager meets you at the same place and time each week. Keeping one plans the next for seven days later and starts a streak: every week you keep in a row adds 10 more friendship, up to 50 extra. A rainy, festival or away day skips that week and the series carries on. Missing one ends it.

![Asking Abigail how often to meet](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/weekly-menu.png)

*After the day and time, the villager asks whether to meet just once or every week.*

![A weekly streak note](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/weekly-streak.png)

*Clint and the player in the saloon after a fourth weekly meetup in a row, with the note "Clint: 4 weeks in a row. +30 friendship."*

## Keep track of your plans

Press N with nobody beside you to see your planned meetups, with weekly ones marked and their streak, and cancel one. You get a reminder in the morning.

![The planned meetups menu](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/plans-menu.png)

*The planned meetups menu lists Clint at the saloon every week with a streak of 3, and Abigail at the town square.*

![Morning reminders for planned meetups](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/morning-reminder.png)

*Two reminders shown as the day starts in the farmhouse: Clint at the Stardrop Saloon at 12:00 pm and Abigail at the town square at 3:00 pm.*

## They walk there and wait

The villager's schedule is rewritten so they leave in time, wait at the spot for two hours, then go back to their normal day. If something blocks the route they are moved to the spot at the meeting time. When they arrive and you are elsewhere, a note tells you they are waiting.

![Abigail waiting at the town square](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/meetup-town-square.png)

*Abigail waiting at the town square meeting spot at 3:00 pm, with the player beside her and the waiting note at the bottom left.*

## Talk to them for friendship

Talk to them at the spot for +80 friendship, plus any streak bonus. If you never come, they lose 50 friendship and a note says they waited.

![Clint waiting at the Stardrop Saloon](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/meetup-saloon.png)

*Clint greeting you at the Stardrop Saloon at 12:00 pm.*

![A missed meetup note](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/missed-meetup.png)

*On the farm at 5:00 pm after missing the 3:00 pm meetup, with the note "Abigail waited for you at the town square, but you never came."*

## Villagers say no with a reason

They decline when they know you too little, already have plans with you, you have three planned, the day is too far ahead or a festival, the place is closed, the weather is bad at an outdoor place, or they cannot get away. Krobus, Dwarf, Sandy and Leo are excluded by default.

![Sam turns down the request](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/refused.png)

*Sam, a villager the player has not met properly, declines with "I don't think we know each other well enough for that yet."*

## Set it up your way

Every number is in `config.json` and, with Generic Mod Config Menu installed, in its menu: hearts needed, most meetups at once, days ahead, notice, wait time, rewards and the streak bonus. You can add your own meeting places with a location and tile.

![The NPC Meetup page in Generic Mod Config Menu](https://raw.githubusercontent.com/cjber/npc-meetup/main/docs/screenshots/gmcm-settings.png)

*The NPC Meetup page in Generic Mod Config Menu with the default settings.*

## Languages

The mod is available in English, French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

Works with Stardew Valley 1.6.15 on SMAPI 4.5.2 or later, in single-player and multiplayer. In multiplayer the host plans and cancels meetups and earns the friendship; farmhands see planned meetups and get the same notes. Generic Mod Config Menu is optional. Mods that replace villager schedules wholesale on the day of a meetup can override the walk, and the villager is then moved to the spot at the meeting time.

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/npc-meetup/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)
