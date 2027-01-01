# Modifier tiers

The bundled [RePoE PoE2 modifiers](https://repoe-fork.github.io/poe2/mods.min.json) and [equipment bases](https://repoe-fork.github.io/poe2/base_items.min.json) were downloaded on 2027-01-01 (last modified 2026-12-30). Game data belongs to Grinding Gear Games. The catalog only keeps released equipment and item-domain prefixes and suffixes that have a positive spawn weight somewhere. For a given base, the first matching spawn tag decides eligibility, including a zero that blocks later tags. These weights tell us what can roll, not the odds. Jewels and waystones are outside this catalog.

After a patch, download both exports to local files and run from the repository root, giving their last modified date:

```sh
python3 ExileAlmanac/Workbench/Modifiers/Data/make-modifiers.py /path/to/mods.min.json /path/to/base_items.min.json YYYY-MM-DD
```

Commit the reduced catalog, not the downloads. Run the specs and compare a few current Ctrl+Alt+C copies with the results. The tag and item-level rules and the within-range positions come from the catalog and copied text. Tier 1 is the best; inferred tiers count down through the levels of a family that can spawn on that base. A copied tier takes precedence. A percentage through a roll range is not a probability. When two affixes add to the same displayed number, their individual rolls are not known.

Ctrl+C does not show which lines belong together, so multiple combinations can fit. The ordinary pool cannot explain every special modifier. When one or two lines stand in the way, and only one choice of lines makes the rest fit, those lines are set apart as outside the pool and the rest is explained; the open slots are then a range, because nobody knows whether the odd line is a prefix or a suffix. The search stops at a fixed limit instead of returning an incomplete set of explanations as certain. Ctrl+Alt+C lets the game tell you the actual tiers and groups of lines. What can still roll is based on the known or possible occupied groups, not a recommendation about crafting. No events or derived modifier facts are saved.
