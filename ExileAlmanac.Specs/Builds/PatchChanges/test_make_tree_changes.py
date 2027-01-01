"""Run with python3 -B ExileAlmanac.Specs/Builds/PatchChanges/test_make_tree_changes.py."""
from importlib import import_module
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / 'ExileAlmanac/Builds/Data'))
compare = import_module('make-tree-changes').compare


def node(name, *stats, neighbours=(), **extra):
    return dict(name=name, stats=list(stats), out=list(neighbours), x=1, **extra)


def tree(nodes):
    return dict(nodes=nodes, classes=[dict(ascendancies=[dict(id='unused', name='')])], skillOverrides={})


class WhenComparingExports(unittest.TestCase):
    def test_names_stats_kinds_added_and_gone(self):
        old = tree({'1': node('Cloud', '+2 cold'), '2': node('Lost', '+3 cold')})
        new = tree({'1': node('Storm', '+4 cold', isNotable=True), '3': node('New', '+2 mana')})
        changed, gone, added = compare(old, new)
        self.assertEqual((changed['nameBefore'], changed['nameAfter']), ('Cloud', 'Storm'))
        self.assertEqual((changed['statsBefore'], changed['statsAfter']), (['+2 cold'], ['+4 cold']))
        self.assertEqual(changed['kindAfter'], 'Notable')
        self.assertTrue(gone['isGone'])
        self.assertTrue(added['isNew'])

    def test_connections_are_undirected(self):
        before = tree({'1': node('Cloud', neighbours=['2']), '2': node('Storm'), '3': node('Rain')})
        reversed_edge = tree({'1': node('Cloud'), '2': node('Storm', neighbours=['1']), '3': node('Rain')})
        after = tree({'1': node('Cloud', neighbours=['3']), '2': node('Storm'), '3': node('Rain')})
        self.assertEqual(compare(before, reversed_edge), [])
        cloud, storm, rain = compare(before, after)
        self.assertEqual(cloud['connectionsRemoved'], [dict(number=2, name='Storm')])
        self.assertEqual(cloud['connectionsAdded'], [dict(number=3, name='Rain')])
        self.assertEqual(storm['connectionsRemoved'], [dict(number=1, name='Cloud')])
        self.assertEqual(rain['connectionsAdded'], [dict(number=1, name='Cloud')])

    def test_ignores_markup_order_masteries_and_unnamed_ascendancies(self):
        before = tree({'1': node('Cloud', '+2 [Cold|cold]', '+3 mana')})
        after = tree({'1': node('Cloud', '+3 mana', '+2 cold'), '2': node('Mastery', isMastery=True),
                      '3': node('Ascendancy', ascendancyId='unused')})
        self.assertEqual(compare(before, after), [])


if __name__ == '__main__':
    unittest.main()
