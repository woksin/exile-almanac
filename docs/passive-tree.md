# The passive tree

The Builds screen draws the passives in each saved version of a build. The data is Grinding Gear Games' own [passive tree export](https://github.com/grindinggear/poe2-skilltree-export), commit `1a72b08b`, patch 1.0.1. The game data belongs to Grinding Gear Games. The almanac uses none of the art: every dot, line and colour is its own.

## Update it after a patch

Download the tree's JSON file from the export and run:

```sh
python3 ExileAlmanac/Builds/Data/make-passive-tree.py path/to/tree.json 1.0.1 1a72b08b
```

The last two are the patch and the commit it comes from. The screen shows the patch. The script writes `passive-tree.json`, which the browser fetches when somebody opens the tree. Its file header explains the short rows. The check for a code from another patch is in `Builds/Growing/TreeSection.tsx` (`1_0`) and has to follow a new tree.

Then generate the patch history from the exported files, oldest first. Give each export its patch name, commit and publication time (the Git commit time, **not** when the patch went live). Keep the previous exports in the command, so earlier comparisons are not lost:

```sh
python3 ExileAlmanac/Builds/Data/make-tree-changes.py \
  --export path/to/tree-73854d1d.json '1.0.0 preview' 73854d1d 2026-12-11T00:09:41Z \
  --export path/to/tree-c3f507bf.json 1.0.0c c3f507bf 2026-12-17T03:02:03Z \
  --export path/to/tree-1a72b08b.json 1.0.1 1a72b08b 2026-12-23T21:32:56Z
```

Commit the generated `tree-changes.json`. It compares cleaned names and stats, passive kinds and the undirected connections included in the drawing. Stat order, markup and layout alone do not count. The almanac compares **publication** time with the time the build was saved, the time of the log step, or the time the plan was kept. It cannot tell when a code was made or whether a patch went live before the export. Gone passives and passives outside the displayed ascendancy can be listed without being drawn on the current tree.

## What it draws

- The character's own ascendancy lies in the middle, scaled to fit. The others are left out, and passives taken there are counted and said.
- Some classes see another passive in the same spot. The export lists those pairs, and the tree shows the one the class of the build sees. A code may use either number.
- Masteries are left out: they are pictures without stats. So are passives of ascendancies the export has no name for. Passives that only one ascendancy can see are shown for that one only, and those joined to nothing only when a build has them.
- Numbers the tree does not have are counted and said, never dropped in silence.

## What is a guess

- The export gives the centre of the arc for some connections only. Two passives on the same orbit of one group without a centre are joined along that orbit, and the rest by a straight line.
- Path of Building writes the tree a code was made for, such as `0_4`. The almanac takes `1_0` to mean patch 1.0, and says so when a code has another one.

## Plan on it

A plan starts from a saved version or from an empty tree of a class. Pick passives, and `Builds/TreePlans/route.ts` finds the way to them in the fewest points. Everything taken already counts as one place, so a route can leave from any of it.

- Up to 8 wanted passives the answer is exact (Dreyfus and Wagner's method). Above that the almanac joins the nearest first, then takes up to 5 that lie together off the route and puts them back in the shortest way, until that no longer helps. The screen says which of the two it was.
- The search runs in a web worker, because 8 passives take about 50 ms on a fast machine and each one more takes over twice as long.

What a route never walks through, from what the export says:

- The start of another class, unless the version has it.
- Ascendancy passives. They hang apart from the main tree in the data, and a plan leaves them alone.
- Passives only one ascendancy can see, for anyone else, and those joined to nothing.
- Passives with `unlockConstraint.nodes` in the export: they stay locked until the version has all of those passives. The bundled file keeps them under `needs`.
- What the plan drops.

What it assumes:

- Each passive on the main tree costs one point. Jewel sockets are walked through like any other.
- All the passives in `unlockConstraint.nodes` are needed, not only one of them.
- Passives for one weapon set alone do not carry a route. Taking one for both sets counts as a point, and dropping one gives none back.
- Passives that hung loose before the plan, as some keystones and jewels allow, are left in peace. Only what the plan cuts off is shown as loose.
- How many points a level gives is not in the export. "Short" compares the plan with what the version had taken at its level.

Stat lines are added up when they are equal but for their first number. Lines where that number is a condition, or that say more or less, are listed as they are. That choice is made from the words, so an odd line can be listed apart or added when it should not.

## The tree from the game log

The game writes a line for each click on the tree: `Successfully allocated passive skill id: ranged31, name: Careful Aim`, or `unallocated` when a passive is taken back. The wrapper is English in every client language and the name is translated. The shape is confirmed by public tools: [poe2-armory](https://github.com/Blitzritze/poe2-armory), [poe2-core](https://github.com/26wv/poe2-core) and Exiled-Exchange-2-Expedition-Nahar. The text id is looked up in `Builds/Data/passives.json`, which has the id of every passive drawn, so the tree file does not repeat them.

A click is only a plan in the game until the player confirms it, and the log does not say whether that happened. It also leaves out the weapon set, the attribute chosen on an attribute passive, and the character. The character is the one the session was played with, as everywhere in the almanac.

`Builds/TreeFromLog` replays the clicks from the start of the class. At each saved version it goes on from what the version has, because that is certain. What it makes of clicks that do not fit:

- Picked again without being taken back: the first pick counts as cancelled and the later one stands. It can also be a pick for the other weapon set.
- Taken back without being picked: left out. Older lines may be missing.
- Not joined to the start: left out of the tree and listed, as some keystones and jewels do allow it. Loose passives a saved version has are left in peace.
- Not in the version saved next: left out from there on and listed.
- Ids that are not on the character's tree, as those of the atlas may be: left out and counted.

It does not check the number of points against the level, because the almanac has no source for how many points a level gives. A cancelled plan that connects to the rest and was never picked again cannot be told apart until a version is saved.
