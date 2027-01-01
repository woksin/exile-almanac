# Exile Almanac

A companion for Path of Exile 2 that runs on your own machine and remembers how you play: every session, level, death, map, price, sale and craft. Because it keeps the history, it can say what changed and why, not only what something is worth right now.

This product isn't affiliated with or endorsed by Grinding Gear Games in any way.

![Today: each day drawn as a line, coloured by where you were](docs/screenshots/today.png)

![Builds: the passive tree, with what one version kept, added and removed](docs/screenshots/tree.png)

![Planning on the tree: the shortest route to the passives you want](docs/screenshots/planner.png)

**[Try it in the browser](https://www.woksin.com/exile-almanac/demo/)** with invented play, before you install anything.

## What it does

| Screen | What you get |
| --- | --- |
| Today, Sessions | Each day drawn as a line, coloured by where you were. Open a session to see every area. After some hours away, Today starts with what happened since you were last here. |
| Session plan | Say how long you have and what you want to do, and see whether it fits, judged by your own earlier maps and levels. The log ticks off what it can prove. |
| Characters, Campaign | Level against time played, act and area times against your own earlier characters, and permanent reward checklists side by side. |
| Permanent rewards | A checklist by character and act. Match passive points from the log and tick the rest yourself. |
| Levelling guide | Your current character against one you played before, in the order that one went: when it got to each area, at what level, and which permanent rewards are still open along the way. Notes you write on an area come back when any character enters it. |
| Follow a build | Paste a Path of Building guide for a character. See the next passives, compare its gems and gear with yours, and turn a guide item into a wish. |
| Builds | Versions of a character's build from Path of Building codes: what changed in gems, items and passives, and how you played before and after. The passive tree is drawn too, and a slider over your versions shows it grow. The clicks on the tree in the game log are followed too, with the order you picked passives in. Plan on it: pick the passives you want and see the way there in the fewest points. Download any version or the full history for the in-game Build Planner. |
| Passive tree patches | See which passives an export changed on your saved build or the tree from your log, and whether it changed a kept plan. Search all changes and mark them on the tree. |
| Maps | Every map from first portal to last, with your fastest, usual and latest time in each. Name a strategy and compare maps per hour, deaths and yield. |
| Boss fights | Every try in a boss arena, with its length, deaths and how your latest tries compare with your first. Mark the wins yourself, since the log never says who won. |
| Drops | Log what drops while you map, with its value that day and today. After 20 logged maps it says how often each thing drops, as a range, per strategy and area. |
| Waystones | Paste copied waystones and see what your own rules say: what to avoid, what to look for and why. Compare several, and look up your earlier runs of the map. Say which one you open, and see how your maps went with each modifier and without it. |
| Deaths | What led up to each death and what the level cost, patterns measured against time played, and the causes and lessons you write down. |
| Prices | What people really paid on the currency exchange, with history, and a watch that tells you when an item reaches your price. |
| Exchange | How the last day on the currency exchange went for an item: which payment got sellers the most, how much is on offer against how much trades, and at what time of day. |
| Worth, Sales | Count what you own and see whether it grew from items or from prices. Follow what you sell and how long it takes. |
| What your hours brought | Compare item change per hour or map between stash counts, with prices kept apart. |
| Saving up | Name something to save for. See how far you are, what is left at your own pace, and how much of the gap is the price moving. |
| Guess the price | Ten questions on what goods are worth, drawn from the real prices. It shows which categories you misjudge, and whether that changed once there are enough answers. |
| Wanted | Write down what you are looking for, including minimum weapon damage per second, and keep the address of your own trade search with it. Check a copied item against your wishes and what you wear, then record what you found. |
| Notebook, Gear | Keep items you copied, find them by modifier, and compare weapon damage per second and armour properties. See what worn gear adds up to, how far each resistance is from its maximum, and what you wore when you died. |
| Mix your gear | Find the fewest swaps from your notebook that reach your resistance and other gear goals. See the closest mixes when nothing reaches them. |
| [Modifiers](docs/modifiers.md) | See tiers and roll ranges on copied gear, count open slots, and look up which modifiers can still roll at that item level. Plain copies may have more than one explanation. |
| Paste an item | Paste a game copy outside a field, or choose Look at an item in Find. See what the almanac knows and choose what to record. |
| Crafts | Plan a craft with your own chances and a limit, see what it may cost and how that compares with buying, then follow what it really cost. |
| Chances | How likely something is over a number of tries, how many tries it takes, and how lucky a result was. You give the chance. |
| Searches, Loot filter | Search texts tested on real items, and filter rules that follow prices. |
| Hindsight | What you sold, kept and used in crafts, at later prices. |
| Weeks, Explorer | Each week summed up, and every area you entered as a card to group and filter. |
| Your league | The story so far, one idea to a card. Any card can be saved as a picture, with character names left out unless you ask for them. |
| Then and now | Two of your own starts, leagues or characters, at the same hours played or days in: level, maps, deaths, campaign and noted worth. |
| Look back | Your recent play beside your own usual range. It names at most one thing, asks what you make of it, and follows the number if you try something. |
| Time capsules | A note or prediction that stays sealed until a date, a level or a price, and then shows how things were beside how they are. |
| Second screen | `/now` in large type for a tablet or second monitor on this machine. Add `?transparent=1` for a browser source in OBS. |
| Find | Ctrl+K (Cmd+K), `/` or the Find button: go to a page, a character, a map, a priced good, a notebook item or a session by its date. |
| Ask your almanac | Ask on the page with a model you run or choose, off until you set one up. Under each answer are the queries it used, with links to the same figures. Or connect an outside assistant. See [Asking on the page](ExileAlmanac/Ask/asking.md). |
| All pages | What every page answers. Put the ones you use at the top of the menu and hide the rest. |
| Keeping | Export everything, restore player history into a new almanac, or see how to start over. |

- **Marked days.** Mark a patch, a new controller or a holiday, and see it on the charts over time. Look back says when one lies inside the play it compares.
- **What it could not read.** Keeping lists item lines the almanac does not understand, as text you can copy into a bug report.

| | |
| --- | --- |
| ![A copied ring pasted on the Maps page: the wish it meets and how it compares with what is worn](docs/screenshots/paste.png) | ![Modifiers: the tier of each line on a copied ring, the room left and what can still roll](docs/screenshots/modifiers.png) |
| ![What your hours brought: item change per hour between stash counts](docs/screenshots/hours.png) | ![Builds: what a patch changed on your tree, before and after](docs/screenshots/patch-changes.png) |
| ![Prices: what rose and fell since yesterday, and the price board](docs/screenshots/prices.png) | ![Maps: how long each map took, and where you died](docs/screenshots/maps.png) |
| ![One item: its price day by day since the league started](docs/screenshots/price.png) | ![Weeks: each week summed up](docs/screenshots/weeks.png) |
| ![Deaths: what led up to each one and what it cost](docs/screenshots/deaths.png) | ![Gear: a copied ring measured against the one that is worn](docs/screenshots/gear.png) |
| ![Your league: the story so far, a card at a time](docs/screenshots/league.png) | ![Builds: level over time with a line where each version began](docs/screenshots/builds.png) |
| ![Boss fights: every try in an arena, and how the latest compare with the first](docs/screenshots/bosses.png) | ![Waystones: copied waystones held against your own rules](docs/screenshots/waystones.png) |
| ![Levelling guide: this character beside one you played before](docs/screenshots/levelling.png) | ![Chances: how likely something is over a number of tries](docs/screenshots/chances.png) |
| ![Waystones: your own maps with a modifier against those without it](docs/screenshots/waystone-cost.png) | ![Then and now: two characters at the same number of hours in](docs/screenshots/then-and-now.png) |
| ![Permanent rewards: what a character has taken and what is still open](docs/screenshots/rewards.png) | ![Wanted: the damage per second of a copied spear checked against a wish and the spear in use](docs/screenshots/wanted.png) |
| ![Second screen: where you are, in large type](docs/screenshots/now.png) | ![Look back: recent play beside your own usual range](docs/screenshots/look-back.png) |
| ![Builds: the passive tree read from clicks in the game log](docs/screenshots/logged-tree.png) | |

The characters in the pictures are invented. The prices are real, and the build is read from a public Path of Building code.

## Where the information comes from

- **The game's log file** (`Client.txt`). The almanac reads it and never writes to it. The log also names people you play with, so nothing is stored about a name until you say it is yours. Chat is not stored.
- **Items you copy** in the game with Ctrl+C and paste into the almanac.
- **Codes you paste** from Path of Building for Path of Exile 2. The almanac reads the code itself and never visits a build site.
- **Grinding Gear Games' public currency exchange history** (`web.poecdn.com`) for prices, one file per finished hour. No sign-in, nothing about you is sent. Set `Market:Collect` to `false` to turn that off.

It does not log in to the game or your account, draw over the game, press keys, or read the game's memory. Everything is stored on this machine, and the web server only listens on this machine. If you set up a model to [ask on the page](ExileAlmanac/Ask/asking.md), your questions and the figures it looks up go to the address you gave, and nowhere else.

## Run it

### Docker Desktop

Install and start [Docker Desktop](https://www.docker.com/products/docker-desktop/). Save [compose.yaml](compose.yaml) in a folder of its own and open a terminal there. No source checkout is needed.

Set `POE2_LOGS` to the folder containing `Client.txt`, not to the file itself. On Windows, Steam can open the install folder with **Manage → Browse local files**. The standalone install is usually in `C:\Program Files (x86)\Grinding Gear Games\Path of Exile 2`. In either install, use the `logs` subfolder. Set `TZ` to the IANA time zone where you played, so the log’s times are read correctly. Replace the example below with yours.

**Windows PowerShell:**

```powershell
$env:POE2_LOGS = 'C:\Program Files (x86)\Steam\steamapps\common\Path of Exile 2\logs'
$env:TZ = 'America/New_York'
docker compose up -d
```

**macOS or Linux:**

```bash
export POE2_LOGS="$HOME/.local/share/Steam/steamapps/common/Path of Exile 2/logs"
export TZ='Europe/Oslo'
docker compose up -d
```

Open <http://localhost:5210>, go to **Game log**, check the time zone and choose `/game/Client.txt`. If you only want to upload a copy, you can leave `POE2_LOGS` unset. Docker mounts `./logs` by default, but you still need the right time zone for the upload.

To update, set the same variables again if you opened a new terminal (or keep them in a `.env` file beside `compose.yaml`), then run `docker compose pull` and `docker compose up -d`. The named Docker volume `exile-almanac_chronicle-data` keeps your history through updates and ordinary stops. See **Keeping** before deleting that volume or starting over.

### From source

You need the .NET 11 SDK, Docker, and Node.js 20.19 or 22.12 and later with Corepack.

```bash
cd ExileAlmanac
corepack yarn install
corepack yarn build
cd ..
dotnet run --project ExileAlmanac.Composition
```

When the `backend` resource is running in the Aspire dashboard, open <http://localhost:5210>. Then go to **Game log** and choose your log file. The usual places are:

- Steam: `C:\Program Files (x86)\Steam\steamapps\common\Path of Exile 2\logs\Client.txt`
- Standalone: `C:\Program Files (x86)\Grinding Gear Games\Path of Exile 2\logs\Client.txt`

On another machine than the game, upload the file instead. Aspire stores history in its own Docker volume; see **Keeping** for backup and reset instructions.

### Try it with invented play

No game log at hand? Start the almanac with `Almanac__Demo` set, and it fills itself with five weeks of invented play by two invented characters:

With Docker, set `ALMANAC_DEMO` to `true` (`$env:ALMANAC_DEMO = 'true'` in PowerShell, `export ALMANAC_DEMO=true` elsewhere) and run `docker compose up -d`. From source:

```bash
Almanac__Demo=true dotnet run --project ExileAlmanac.Composition
```

The invented vault count, sales, craft and drops use today's real prices, so they appear a minute or two later, when the prices are in. They are dated now, because the almanac lets nobody write its past.

Invented play is kept in an event store of its own, `ExileAlmanacDemo`, and never mixes with yours. The demo therefore takes no log or export of your own. Start without `Almanac__Demo` to go back to your almanac.

For frontend work, run `corepack yarn dev` in `ExileAlmanac/` beside the app.

## How it is built

Events are stored in [Chronicle](https://www.cratis.io) and everything on screen is worked out from them. [Arc](https://www.cratis.io) connects the C# commands and queries to React with generated TypeScript, and queries push changes to the browser as they happen. The explorer is the PivotViewer from Cratis Components. Docker Compose starts the published app and Chronicle. Aspire starts them when you run from source.

[docs/event-model.md](docs/event-model.md) lists the events and who uses them.

## Credits

The build code format and the names of its numbers follow [Path of Building](https://github.com/PathOfBuildingCommunity/PathOfBuilding-PoE2) (MIT). Area, item, class and passive names come from [RePoE](https://github.com/repoe-fork) and belong to Grinding Gear Games. Localized level line formats come from [Exiled Exchange 2](https://github.com/Kvan7/Exiled-Exchange-2) (MIT). The passive tree is drawn from Grinding Gear Games' own [passive tree export](https://github.com/grindinggear/poe2-skilltree-export), patch 1.0.1, without any of its art. [docs/passive-tree.md](docs/passive-tree.md) tells how to update it.
