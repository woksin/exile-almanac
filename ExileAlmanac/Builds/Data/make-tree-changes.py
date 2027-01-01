#!/usr/bin/env python3
"""Compare consecutive GGG passive tree exports. Source and update steps: docs/passive-tree.md."""
import argparse
from collections import Counter
from datetime import datetime
from importlib import import_module
import json
from pathlib import Path
import sys

# This local tool imports the tree generator under its command-line filename.
sys.dont_write_bytecode = True
tree_export = import_module('make-passive-tree')
KINDS = ('Small passive', 'Notable', 'Keystone', 'Jewel socket', 'Start')


def snapshot(tree: dict) -> tuple[dict, dict]:
    kept = tree_export.kept_nodes(tree)
    neighbours = {number: set() for number in kept}
    for left, right, _ in tree_export.connections(kept):
        neighbours[left].add(right)
        neighbours[right].add(left)
    owners = [owner for entry in tree['classes'] for owner in (entry, *(a for a in entry['ascendancies'] if a['name']))]
    overrides = {str(number) for owner in owners for number in tree_export.pairs(owner.get('overridePairs')).values()}
    nodes = {number: tree['skillOverrides'][number] for number in overrides - kept.keys()}
    return (kept | nodes), neighbours


def compare(before: dict, after: dict) -> list[dict]:
    old_nodes, old_links = snapshot(before)
    new_nodes, new_links = snapshot(after)
    changes = []
    for number in sorted(old_nodes.keys() | new_nodes.keys(), key=int):
        old, new = old_nodes.get(number), new_nodes.get(number)
        old_name = tree_export.clean(tree_export.node_name(before, old)) if old else ''
        new_name = tree_export.clean(tree_export.node_name(after, new)) if new else ''
        old_stats = [tree_export.clean(stat) for stat in old.get('stats', [])] if old else []
        new_stats = [tree_export.clean(stat) for stat in new.get('stats', [])] if new else []
        old_kind = KINDS[tree_export.kind(old)] if old else ''
        new_kind = KINDS[tree_export.kind(new)] if new else ''
        previous, following = old_links.get(number, set()), new_links.get(number, set())
        added, removed = following - previous, previous - following
        if old and new and old_name == new_name and Counter(old_stats) == Counter(new_stats) and old_kind == new_kind and not (added or removed):
            continue
        changes.append(dict(
            number=int(number), nameBefore=old_name, nameAfter=new_name, statsBefore=old_stats, statsAfter=new_stats,
            kindBefore=old_kind, kindAfter=new_kind, isNew=old is None, isGone=new is None,
            connectionsAdded=links(after, new_nodes, added), connectionsRemoved=links(before, old_nodes, removed),
        ))
    return changes


def links(tree: dict, nodes: dict, numbers: set) -> list[dict]:
    return [dict(number=int(number), name=tree_export.clean(tree_export.node_name(tree, nodes[number])))
            for number in sorted(numbers, key=int)]


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--export', nargs=4, metavar=('FILE', 'PATCH', 'COMMIT', 'PUBLISHED'), action='append', required=True)
    exports = parser.parse_args().export
    published = [datetime.fromisoformat(entry[3].replace('Z', '+00:00')) for entry in exports]
    if len(exports) < 2 or any(at.utcoffset() is None for at in published) or any(left >= right for left, right in zip(published, published[1:])):
        parser.error('give at least two exports, in strictly increasing order of publication, with time zones')

    def read(entry: list[str]) -> dict:
        return json.loads(Path(entry[0]).read_text(encoding='utf-8'))

    before = read(exports[0])
    patches = []
    for entry in exports[1:]:
        after = read(entry)
        _, name, commit, at = entry
        changes = compare(before, after)
        patches.append(dict(name=name, commit=commit, published=at, changes=changes))
        print(f'{name}: {len(changes)} changed passives')
        before = after

    output = Path(__file__).with_name('tree-changes.json')
    with output.open('w', encoding='utf-8') as file:
        dump = lambda value: json.dumps(value, ensure_ascii=False, separators=(',', ':'))
        file.write('[\n' + ',\n'.join(dump(patch) for patch in patches) + '\n]\n')


if __name__ == '__main__':
    main()
