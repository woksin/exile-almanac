#!/usr/bin/env python3
"""Keep the equipment and ordinary affixes from local RePoE PoE2 exports."""
import json
import re
import sys
from pathlib import Path
from typing import Any


# The labels the game copies, where the RePoE class is not just a singular noun.
CLASSES = {
    'Body Armour': 'Body Armours', 'Boots': 'Boots', 'Gloves': 'Gloves', 'Staff': 'Staves', 'Warstaff': 'Quarterstaves', 'Focus': 'Foci',
    'TowerShield': 'Tower Shields', 'CrestShield': 'Crest Shields',
    'One Hand Mace': 'One Hand Maces', 'Two Hand Mace': 'Two Hand Maces',
    'One Hand Sword': 'One Hand Swords', 'Two Hand Sword': 'Two Hand Swords',
    'One Hand Axe': 'One Hand Axes', 'Two Hand Axe': 'Two Hand Axes',
    'FishingRod': 'Fishing Rods', 'TrapTool': 'Traps',
}


def clean(text: str) -> str:
    text = re.sub(r'\[(?:[^\[\]|]+\|)?([^\[\]]+)\]', r'\1', text)
    return re.sub(r'<\w+>\{([^{}]*)\}', r'\1', text)


def read(path: Path) -> dict[str, Any]:
    return json.loads(path.read_text(encoding='utf-8'))


def main(mods_path: Path, bases_path: Path, date: str) -> None:
    mods = [
        [mod['name'], mod['groups'], mod['generation_type'], clean(mod['text']), mod['required_level'],
         [[stat['id'], stat['min'], stat['max']] for stat in mod['stats']],
         [[entry['tag'], entry['weight']] for entry in mod['spawn_weights']]]
        for _, mod in sorted(read(mods_path).items())
        if mod['domain'] == 'item' and mod['generation_type'] in ('prefix', 'suffix')
        and any(entry['weight'] > 0 for entry in mod['spawn_weights'])
    ]
    bases = sorted({
        (base['name'], CLASSES.get(base['item_class'], base['item_class'] + 's'), tuple(sorted(base['tags'])))
        for base in read(bases_path).values()
        if base['domain'] == 'item' and base['release_state'] == 'released' and base['item_class'] != 'HiddenItem'
    })
    reduced = {'date': date, 'modifiers': mods, 'bases': bases}
    Path(__file__).with_name('modifiers.json').write_text(
        json.dumps(reduced, ensure_ascii=False, separators=(',', ':')) + '\n', encoding='utf-8')


if __name__ == '__main__':
    main(Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3])
