# The passive tree

The Builds screen draws the passives in each saved version of a build. The data is Grinding Gear Games' own [passive tree export](https://github.com/grindinggear/poe2-skilltree-export), commit `1a72b08b`, patch 1.0.1. The game data belongs to Grinding Gear Games. The almanac uses none of the art: every dot, line and colour is its own.

## Update it after a patch

Download the tree's JSON file from the export and run:

```sh
python3 ExileAlmanac/Builds/Data/make-passive-tree.py path/to/tree.json 1.0.1 1a72b08b
```

The last two are the patch and the commit it comes from. The screen shows the patch. The script writes `passive-tree.json`, which the browser fetches when somebody opens the tree. Its file header explains the short rows. The check for a code from another patch is in `Builds/Growing/TreeSection.tsx` (`1_0`) and has to follow a new tree.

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
