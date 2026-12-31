#!/usr/bin/env python3
"""Reduce RePoE's data/passive_skill_trees/Default.json to the data the almanac uses.

Source: https://github.com/repoe-fork/poe2/blob/master/data/passive_skill_trees/Default.json
Game data belongs to Grinding Gear Games. Run with the path to a local copy of the source.
"""
import json
import re
import sys
from pathlib import Path


def kind(node: dict) -> str:
    if node.get('ascendancy'):
        return 'ascendancy'
    for flag, label in [('is_jewel_socket', 'jewel socket'), ('is_keystone', 'keystone'), ('is_notable', 'notable')]:
        if node.get(flag):
            return label
    return 'small'


def main(source: Path) -> None:
    nodes = json.loads(source.read_text(encoding='utf-8'))['passives']
    output = Path(__file__).with_name('passives.json')
    with output.open('w', encoding='utf-8') as file:
        file.write('{\n')
        rows = (
            f'"{number}":{json.dumps([node["id"], name, kind(node)], ensure_ascii=False, separators=(",", ":"))}'
            for number, node in sorted(nodes.items(), key=lambda entry: int(entry[0])) if node['id']
            for name in [re.sub(r'\[(?:[^\[\]|]+\|)?([^\[\]]+)\]', r'\1', node['name'])]
        )
        file.write(',\n'.join(rows) + '\n}\n')


if __name__ == '__main__':
    main(Path(sys.argv[1]))
