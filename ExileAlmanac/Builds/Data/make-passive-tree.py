#!/usr/bin/env python3
"""Reduce GGG's own passive tree export to what the almanac draws. No art is taken along.

Source: https://github.com/grindinggear/poe2-skilltree-export (commit 1a72b08b, patch 1.0.1)
Game data belongs to Grinding Gear Games.
Run with the path to a local copy of the source, and the patch and commit it is from.

The output, in short names because there are thousands of rows:
  texts      names and stat texts, which nodes point into
  nodes      [number, x, y, kind, name, stats, ascendancy or 0, shown only for this ascendancy ("*": only when taken) or 0]
  links      [node row, node row] for a straight line, with the centre [.., x, y] for an arc (always the short way round)
  overrides  number: [kind, name, stats] of passives that take another's place for some classes
  needs      number: [numbers] of passives that stay locked until those are allocated
  classes    name: {start, over: {number: number that replaces it}, ascendancies: {name: {id, over}}}
"""
import json
import math
import re
import sys
from pathlib import Path

SMALL, NOTABLE, KEYSTONE, JEWEL_SOCKET, START = range(5)
# The class starts lie on a circle around the middle; an ascendancy is moved inside it, as in the game.
ROOM_IN_THE_MIDDLE = 1130


def clean(text: str) -> str:
    text = re.sub(r'\[(?:[^\[\]|]+\|)?([^\[\]]+)\]', r'\1', text)
    return re.sub(r'<\w+>\{([^{}]*)\}', r'\1', text)


def kind(node: dict) -> int:
    if 'classStartIndex' in node or node.get('isAscendancyStart'):
        return START
    if node.get('isJewelSocket'):
        return JEWEL_SOCKET
    if node.get('isKeystone'):
        return KEYSTONE
    return NOTABLE if node.get('isNotable') else SMALL


class Texts:
    def __init__(self) -> None:
        self.rows: dict[str, int] = {}

    def add(self, text: str) -> int:
        return self.rows.setdefault(clean(text), len(self.rows))


def circle(points: list[dict]) -> tuple[float, float, float]:
    """The middle of the nodes and how far the outermost is from it."""
    x = (min(p['x'] for p in points) + max(p['x'] for p in points)) / 2
    y = (min(p['y'] for p in points) + max(p['y'] for p in points)) / 2
    return x, y, max(math.hypot(p['x'] - x, p['y'] - y) for p in points)


def pairs(value: dict | list | None) -> dict:
    return value if isinstance(value, dict) else {}


def kept_nodes(tree: dict) -> dict:
    named = {a['id'] for c in tree['classes'] for a in c['ascendancies'] if a['name']}
    # Masteries are only pictures: they have no stats and cannot be taken.
    return {
        number: node for number, node in tree['nodes'].items()
        if 'x' in node and not node.get('isMastery') and (not node.get('ascendancyId') or node['ascendancyId'] in named)
    }


def node_name(tree: dict, node: dict) -> str:
    if 'classStartIndex' in node:
        return 'Start of ' + ' and '.join(tree['classes'][index]['name'] for index in node['classStartIndex'])
    return node['name']


def connections(kept: dict):
    for number, node in kept.items():
        given = {connection['to']: connection for connection in node.get('connections', [])}
        for other in dict.fromkeys([*given, *node['out']]):
            target = kept.get(other)
            # A line between an ascendancy and the tree says where it belongs, not where to walk.
            if not target or other == number or node.get('hideConnection') or target.get('hideConnection') or node.get('ascendancyId') != target.get('ascendancyId'):
                continue
            yield number, other, given.get(other)


def main(source: Path, patch: str, commit: str) -> None:
    tree = json.loads(source.read_text(encoding='utf-8'))
    kept = kept_nodes(tree)
    texts = Texts()

    places = {}
    for ascendancy in {node.get('ascendancyId') for node in kept.values()} - {None}:
        x, y, reach = circle([node for node in kept.values() if node.get('ascendancyId') == ascendancy])
        places[ascendancy] = (x, y, min(1, ROOM_IN_THE_MIDDLE / reach))

    def place(node: dict, x: float, y: float) -> tuple[int, int]:
        middle_x, middle_y, scale = places.get(node.get('ascendancyId'), (0, 0, 1))
        return round((x - middle_x) * scale), round((y - middle_y) * scale)

    def words(node: dict) -> list[int]:
        return [kind(node), texts.add(node_name(tree, node)), texts.add('\n'.join(node.get('stats', [])))]

    def limited(node: dict) -> str | int:
        # Some passives only an ascendancy can see. Others hang loose, joined to nothing, so a walk through the tree never reaches them.
        loose = not node.get('ascendancyId') and not node['in'] and not node['out']
        return node.get('unlockConstraint', {}).get('ascendancy') or ('*' if node.get('isBlighted') or loose else 0)

    rows = {number: index for index, number in enumerate(kept)}
    nodes = [[int(number), *place(node, node['x'], node['y']), *words(node), node.get('ascendancyId') or 0, limited(node)] for number, node in kept.items()]

    links = {}
    for number, other, given in connections(kept):
        node, target = kept[number], kept[other]
        pair = frozenset((number, other))
        centre = None
        if given is not None:
            if 'orbitX' in given:
                centre = (given['orbitX'], given['orbitY'])
        elif node['group'] == target['group'] and node['orbit'] == target['orbit']:
            # The export gives no centre when both lie on the same orbit of one group: the line follows that orbit.
            group = tree['groups'][str(node['group'])]
            centre = (group['x'], group['y'])
        if pair not in links or centre and len(links[pair]) == 2:
            links[pair] = [rows[number], rows[other], *(place(node, *centre) if centre else ())]

    classes = {
        entry['name']: {
            'start': next(int(number) for number, node in kept.items() if index in node.get('classStartIndex', [])),
            'over': pairs(entry.get('overridePairs')),
            'ascendancies': {
                # A variant such as the Abyssal Lich has no nodes of its own and replaces some of the Lich's.
                ascendancy['name']: {'id': ascendancy['id'] if ascendancy['id'] in places else ascendancy['id'].rstrip('b'), 'over': pairs(ascendancy.get('overridePairs'))}
                for ascendancy in entry['ascendancies'] if ascendancy['name']
            },
        } for index, entry in enumerate(tree['classes'])
    }
    replacing = {str(new) for entry in classes.values() for over in [entry['over'], *(a['over'] for a in entry['ascendancies'].values())] for new in over.values()}
    overrides = {number: words(tree['skillOverrides'][number]) for number in sorted(replacing, key=int)}

    # Passives that stay locked until others are allocated.
    needs = {number: node['unlockConstraint']['nodes'] for number, node in kept.items() if node.get('unlockConstraint', {}).get('nodes')}

    def dump(value: object) -> str:
        return json.dumps(value, ensure_ascii=False, separators=(',', ':'))

    output = Path(__file__).with_name('passive-tree.json')
    parts = {'nodes': nodes, 'links': list(links.values()), 'texts': list(texts.rows)}
    output.write_text(
        '{\n' + f'"patch":{dump(patch)},\n"commit":{dump(commit)},\n"classes":{dump(classes)},\n"overrides":{dump(overrides)},\n"needs":{dump(needs)},\n'
        + ',\n'.join(f'"{name}":[\n' + ',\n'.join(map(dump, values)) + '\n]' for name, values in parts.items()) + '\n}\n', encoding='utf-8')
    print(f'{len(nodes)} nodes, {len(links)} links, {len(overrides)} overrides, {output.stat().st_size / 1000:.0f} kB')


if __name__ == '__main__':
    main(Path(sys.argv[1]), sys.argv[2], sys.argv[3])
