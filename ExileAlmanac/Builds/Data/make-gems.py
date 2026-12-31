#!/usr/bin/env python3
"""Extract the gem IDs and classes from a local copy of RePoE's data/base_items.json.

Source: https://github.com/repoe-fork/poe2/blob/master/data/base_items.json
Game data belongs to Grinding Gear Games. Run with the path to a local copy of the source.
"""
import json
import sys
from pathlib import Path


def main(source: Path) -> None:
    items = json.loads(source.read_text(encoding='utf-8'))
    kinds = {'Active Skill Gem': 'active', 'Support Skill Gem': 'support', 'Meta Skill Gem': 'meta'}
    gems = {item_id: kinds[item['item_class']] for item_id, item in items.items() if item['item_class'] in kinds}
    output = Path(__file__).with_name('gems.json')
    output.write_text(json.dumps(gems, indent=0, sort_keys=True, separators=(',', ':')) + '\n', encoding='utf-8')


if __name__ == '__main__':
    main(Path(sys.argv[1]))
