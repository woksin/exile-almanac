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
