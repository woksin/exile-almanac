# Event model

Every event is something that happened, in the player's words. What a screen shows is worked out from the events, so a new question can be asked of old play.

| Stream | Events | Written by |
| --- | --- | --- |
| Log file | `LogFileChosen`, `LogFileForgotten` | Game log screen |
| Character (its name) | `CharacterClaimed`, `CharacterReleased` | Game log and Character screens |
| Play session (its start time) | `PlaySessionStarted`, `AreaEntered`, `CharacterLevelReached`, `CharacterSlain`, `RewardReceived`, `PlaySessionEnded` | Reading the log |
| Price source | `LeagueChosen` | Prices screen |
| Price list (league and category) | `PricesMoved` | Price collector |
| Price watch | `PriceWatchSet`, `PriceTargetReached`, `PriceWatchDropped` | Price screen; the target by a reactor, when prices move and when a watch is set |
| Vault (league) | `VaultCounted` | Worth screen |
| Sale | `ItemOffered`, `ItemRepriced`, `ItemSold`, `ItemWithdrawn` | Sales screen |
| Map run (area and seed) | `RunNoted` | Maps screen |
| Strategy | `StrategyStarted`, `StrategyEnded` | Maps screen |
| Build version | `BuildSaved`, `BuildDiscarded` | Builds screen |
| Craft | `CraftStarted`, `CraftBaseChosen`, `CraftMaterialSpent`, `CraftFinished` | Crafts screen |
| Search | `SearchSaved`, `SearchDiscarded` | Searches screen |

## Decisions worth knowing

- **Reading a log again adds only what is new.** A session is identified by when it started, and `RecordPlay` leaves out entries that are already recorded.
- **A name is stored only once it is claimed.** The log names party members too. Claiming a character reads the log again and adds what was left out before.
- **The log never says who is being played.** `Timeline` works it out from the names around each area and marks a guess as assumed. Sessions, maps, campaign, deaths, weeks and the explorer all build on `Timeline`, so they agree.
- **Prices are recorded when they move**, by 2% or more, not every hour. They are stored in Divine Orbs and converted when shown.
- **What was paid is part of the event.** `VaultCounted` and `CraftMaterialSpent` hold the unit price at that moment, so later prices never change what a craft cost.
- **A map run is not an event.** The same area with the same seed is the same map, so portals are joined when reading. Only what the player adds, the yield and a note, is recorded.
- **`BuildSaved` holds both the meaning and the code.** What changed between versions is worked out when reading, never recorded. The code is kept so it can go back into Path of Building, and its numbers are Path of Building's own.
- **A strategy ends when it is stopped or when another starts.** Maps count towards the one that was running when they were opened.
- **The last day on the exchange is not stored.** The Exchange screen reads the hours the price collector holds in memory, and they are read again after a restart.
- **Hindsight has no events.** Sales, vault counts and crafts already hold what was paid; later prices come from `PricesMoved`.
