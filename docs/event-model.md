# Event model

Every event is something that happened, in the player's words. What a screen shows is worked out from the events, so a new question can be asked of old play.

| Stream | Events | Written by |
| --- | --- | --- |
| Log file | `LogFileChosen`, `LogFileForgotten`, `DeathLineRecognised`, `DeathLineTakenBack` | Game log screen |
| Character (its name) | `CharacterClaimed`, `CharacterReleased` | Game log and Character screens |
| Play session (its start time) | `PlaySessionStarted`, `AreaEntered`, `CharacterLevelReached`, `CharacterSlain`, `DeathsReadFromRecognisedLine`, `RecognisedDeathsTakenBack`, `RewardReceived`, `PassivePicked`, `PassiveTakenBack`, `PlaySessionEnded` | Reading the log |
| Price source | `LeagueChosen` | Prices screen |
| Price list (league and category) | `PricesMoved` | Price collector |
| Price watch | `PriceWatchSet`, `PriceTargetReached`, `PriceWatchDropped` | Price screen; the target by a reactor, when prices move and when a watch is set |
| Vault (league) | `VaultCounted` | Worth screen |
| Sale | `ItemOffered`, `ItemRepriced`, `ItemSold`, `ItemWithdrawn` | Sales screen |
| Saving | `SavingStarted`, `SavingGivenUp`, `SavingFinished` | Saving up screen, one line on Today |
| Session plan | `SessionPlanned`, `PlanStepTicked`, `PlanStepTickWithdrawn`, `SessionPlanClosed` | Session plan screen |
| Map run (area and seed) | `RunNoted` | Maps screen |
| Timed run (a map run, or a character and a campaign area) | `RunTimeCounted`, `RunTimeLeftOut` | Maps and Campaign screens |
| Area (its code) | `AreaNoted`, `AreaNoteRemoved` | Levelling guide |
| Character (its claimed name) | `CampaignRewardTaken`, `CampaignRewardTakenBack` | Permanent rewards checklist |
| Death (character and time) | `DeathExplained` | Deaths screen |
| Boss try (arena and seed) | `BossDefeated`, `BossDefeatRecordedByMistake` | Boss fights screen |
| Strategy | `StrategyStarted`, `StrategyEnded` | Maps screen |
| Drop log | `DropLoggingStarted`, `DropLoggingStopped` | Drops screen |
| Drop | `DropFound`, `DropMoved`, `DropLoggedByMistake` | Drops screen |
| Map run, drops | `RunDropsMissed`, `RunDropsCounted` | Drops screen |
| Waystone rule | `WaystoneRuleAdded`, `WaystoneRuleRemoved` | Waystones screen |
| Opened waystone | `WaystoneOpened`, `WaystoneRunCorrected`, `WaystoneOpenedByMistake` | Waystones screen (what the modifiers cost you), Maps screen |
| Build version | `BuildSaved`, `BuildDiscarded` | Builds screen |
| Followed build | `BuildFollowed`, `FollowedBuildRenewed`, `StageChosen`, `BuildLeft` | Follow a build screen; next passive on the second screen |
| Tree plan | `TreePlanKept`, `TreePlanDropped` | Builds screen, with how much of the route a version saved later has taken |
| Craft | `CraftPlanned`, `CraftPlanAbandoned`, `CraftStarted`, `CraftBaseChosen`, `CraftMaterialSpent`, `CraftFinished` | Crafts screen |
| Wanted item | `ItemWanted`, `WantedItemChanged`, `WantedItemFound`, `SearchGivenUp` | Wanted screen |
| Notebook item | `ItemKept`, `ItemNoted`, `ItemOriginCorrected`, `KeptItemDiscarded`, `ItemPutOn`, `ItemTakenOff` | Notebook and Gear screens |
| Resistances (character name) | `PanelResistancesNoted`, `ResistanceSourcesNoted` | Gear screen |
| Price round | `PriceRoundFinished` | Guess the price screen |
| Search | `SearchSaved`, `SearchDiscarded` | Searches screen |
| Time capsule | `CapsuleSealed`, `CapsuleOpened` | Time capsules screen |
| Thought | `ThoughtWrittenDown` | Look back screen |
| Something to try | `SomethingToTryChosen`, `TryingEnded` | Look back screen |
| Mark on a day | `DayMarked`, `DayMarkWithdrawn` | Charts over time, Today, Look back |

## Decisions worth knowing

- **Mix your gear records nothing.** It searches the current notebook and uses the same resistance notes as trying one piece on Gear.
- **Reading a log again adds only what is new.** A session is identified by when it started, and `RecordPlay` leaves out entries that are already recorded.
- **The player can teach a death line.** The choice is recorded without the character name. Matching notices from claimed characters are added to their sessions. Taking the choice back removes only deaths read using it.
- **A name is stored only once it is claimed.** The log names party members too. Claiming a character reads the log again and adds what was left out before.
- **The log never says who is being played.** `Timeline` works it out from the names around each area and marks a guess as assumed. Sessions, maps, campaign, deaths, weeks and the explorer all build on `Timeline`, so they agree.
- **Then and now needs no event of its own.** It lines up `Timeline` visits and vault counts from each start. A league start is only a day the player typed, or marked (`day-marked`) with the word league; the start read from prices is not used.
- **Prices are recorded when they move**, by 2% or more, not every hour. They are stored in Divine Orbs and converted when shown.
- **What was paid is part of the event.** `VaultCounted` and `CraftMaterialSpent` hold the unit price at that moment, so later prices never change what a craft cost.
- **A price round is one event, once it is finished.** `PriceRoundFinished` holds each question with the prices it was asked at and the choice. Whether a choice was right, and by how much it was off, is worked out when reading. A round that is stopped leaves nothing.
- **A map run is not an event.** The same area with the same seed is the same map, so portals are joined when reading. Only what the player adds, the yield and a note, is recorded.
- **A plan's ticks are worked out from the log.** `PlanStepTicked` is only the player's own word; maps, levels and areas after the plan was made are read from `Timeline`. A plan covers play until it is closed, another is made, or 12 hours pass. Whether it fits is judged by play before it, so the answer does not change afterwards.
- **`PassivePicked` and `PassiveTakenBack` are clicks, not certainties.** The log has the click but not whether it was confirmed, nor whose it was. The character comes from the session, and the tree, its order and what does not fit are worked out when reading. See [the passive tree](passive-tree.md).
- **`BuildSaved` holds both the meaning and the code.** What changed between versions is worked out when reading, never recorded. The code is kept so it can go back into Path of Building, and its numbers are Path of Building's own. The in-game Build Planner download is also worked out when reading. It joins the saved versions with the log's levels, and reads gem IDs from the original code for versions saved without them.
- **Boss tries are read from the log, wins are not.** The log names the arena and the deaths but never who won, so `BossDefeated` is only the player's word. `BossArenas` lists the arenas: those the game's area data (RePoE export) tags `pinnacle_boss`, and side areas whose code names a boss. Citadels are maps and stay on the Maps screen.
- **A strategy ends when it is stopped or when another starts.** Maps count towards the one that was running when they were opened.
- **Checking a wish records nothing.** It matches the words on a visible copied line and checks the first number if the wish has a minimum. Nice-to-haves do not block a match. A found item is saved with its copied text and the price the player entered, if any. Prices are not inferred.
- **A kept item is stored as it was copied.** Lines and totals are read from the text each time, so a better reader also improves old items.
- **Being replaced is not an event.** `Wardrobe` works it out from the next item put on in the same slot. The gear history joins this with `Timeline` for levels and deaths.
- **Sales and craft bases are linked by text.** The game gives a copied item no identity, so an identical copy counts as the same item.
- **Resistances need a number from the player.** Sources disagree on the campaign penalty, so it is typed, or worked out from the character panel. The 75% maximum, the 90% limit and that the penalty leaves chaos alone come from the [wiki](https://www.poe2wiki.net/wiki/Resistance).
- **Drop rates count only whole maps between start and stop.** The player says so before knowing what drops, so empty maps count and lucky ones are not picked.
- **The last day on the exchange is not stored.** The Exchange screen reads the hours the price collector holds in memory, and they are read again after a restart.
- **Hindsight has no events.** Sales, vault counts and crafts already hold what was paid; later prices come from `PricesMoved`.
- **What your hours brought has no events.** It compares consecutive counts in the selected league, reusing Worth's split between items and prices. Recorded sales and craft costs are parts of the item change, not extra income or spending. Wanted purchases and claimed play are matched by time only, and omitted when count or trade history from another league overlaps the stretch. Drops are not added to the count. Strategy ranges use at least three stretches with 90% or more of the logged play under the same named strategy.
- **The log never says what killed the player.** The Deaths screen works out what led up to a death and compares deaths with time played. Only the player can say the cause, as `DeathExplained`.
- **A pattern is a rate, not a count.** Deaths are divided by the time played under a condition, towns and hideouts left out. A difference is named only when chance alone would give it less than once in a hundred, and it assumes deaths are independent, which several in a row are not quite.
- **A best time needs a finished area.** A time with a death, under a minute, or in the area the player was last seen in does not count. The log does not say whether an area was completed, so the player can overrule this either way.
- **A note belongs to the area, not to a character.** It is keyed by the area code, so it comes back for every later character. Taking it away is a fact of its own, `AreaNoteRemoved`, never an empty `AreaNoted`.
- **The levelling guide has no events of its own.** It lays the current character beside one earlier character. "Next up" is the first area after the current one, in the order the earlier character went, that this one has not entered. It is what the player did before, not the shortest way.
- **The league story counts play from a day the player chooses.** The log never names a league, so only prices, counts, sales and crafts are known to belong to one. A card with too little behind it is left out.
- **A capsule keeps its note back.** The read model for the screen leaves the note empty until `CapsuleOpened`. Then and now are both worked out from the events up to that moment, so nothing is copied into the capsule.
- **The export is the event log itself**, one event per line in the order recorded, between a header with the format's version and a footer with the count. Raise the version when an older reader would misread a line.
- **Restoring an export keeps player history, not feed prices.** In a new almanac the checked events are appended in one batch, in file order, with their source IDs and occurred times. Chronicle assigns new sequence numbers. `PricesMoved` is skipped. The collector uses its existing backfill window of about a month, so older feed prices are not recovered. Restored facts do not reach price watches again, pop a new notice for historic reaches, or read local log files; choose the game log again to follow it. The format does not carry other Chronicle metadata, read models or browser settings.
- **A visit to the almanac is not an event.** The browser remembers when it last showed the almanac. The "Since you were last here" briefing is a query from that moment, shown after a pause of four hours or more.
- **Which map a waystone opened is worked out, not recorded.** It is the first new map run within 15 minutes after the player said they were opening it. Of several before one map only the last counts, a run has one waystone at most, and the player's own pick wins. The modifier comparison uses only finished runs with a recorded, identified waystone, needs 10 maps on each side before it compares, and tests maps with a death with the same chance rule as the death patterns.
- **A pasted waystone is not recorded until the player says they are opening it.** The verdict is what those rules say, each weighing the same, never a claim about the game. A rule keeps # for each number, so it holds whatever was rolled. The copied text does not name the map, so the player picks it.
- **Looking back records only the player's words.** What stands out is worked out again each time from `Timeline`, map runs and the death patterns, so it is not an event. One rule serves every number: outside the middle 80 percent of earlier stretches of three days with play. A try keeps its start and its number's name, never a result, because later play and corrections change both sides.
- **A goal keeps only what the player decided.** `SavingStarted` holds the price and the counted worth of that moment, so later changes can be split into items earned, the target's price and the prices of what is held. Having enough is worked out, not recorded: a price move can undo it. A different target is a new goal, which keeps the split honest. The pace is a range over stretches between counts with at least an hour of play, the middle half of the latest ten, and needs three. The log never names a league, so all play counts.
- **A league start is not an event.** `LeagueStarts` reads it from the prices: a league that had no trade for the first three days or more of the month the almanac looked back over, and has later, started in between. An older league gets no start. The game log lines the almanac reads carry no version, so a game update is not marked on its own.

## Copied gear numbers

Weapon damage per second is read from the copied properties, not from the modifier lines: average each damage range, multiply by attacks per second, then add physical, elemental and chaos damage. Some elemental ranges are not labelled by type. Those still count towards elemental and total damage. Critical hit chance is shown separately and is not part of the calculation. The number does not include reloads, skills, passives or support gems. Spell weapons without attack properties have no number. Armour, evasion and energy shield are copied separately.

The [Path of Building PoE2 clipboard specs](https://github.com/PathOfBuildingCommunity/PathOfBuilding-PoE2/blob/HEAD/spec/System/TestItemParse_spec.lua) and [Exiled Exchange 2 clipboard examples](https://github.com/Kvan7/Exiled-Exchange-2/blob/HEAD/renderer/specs/Parser/items.ts) show the property formats. [Path of Building PoE2's weapon calculation](https://github.com/PathOfBuildingCommunity/PathOfBuilding-PoE2/blob/HEAD/src/Classes/Item.lua) multiplies local physical damage by `1 + quality / 100` for ordinary weapon quality. The almanac replaces that factor with `1.20` for the 20% estimate. The copied damage bounds are already rounded, so this is not an exact prediction.

No gear events are needed to calculate these numbers. `ItemWanted` and `WantedItemChanged` may include a minimum for physical, elemental or total damage per second in their wish details. Older wishes have no damage requirement. They may also include the address of a trade search the player made; only https addresses under `/trade2/` on pathofexile.com are kept and opened, and the almanac never calls them. A copied item without readable attack damage cannot meet a damage requirement.

## Campaign rewards

The checklist catalog uses [Path of Exile 2 quest data](https://poe2db.tw/us/Quest), read 2027-01-01. The game log still supplies `RewardReceived`; since patch 1.0 it only reports passive point grants. Matching a grant to a catalog reward is a guess based on where the character has been, not a new event. A visit alone never means the reward was taken.

The player's own ticks and undos are separate events on the claimed character's stream. They take precedence over log matches and are included in exports and restores. Undoing a tick reveals any match still in the log.
