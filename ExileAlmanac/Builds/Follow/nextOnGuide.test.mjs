import assert from 'node:assert/strict';
import test from 'node:test';
import { nextOnGuide } from './nextOnGuide.ts';

const point = (aim, has, landmark = false, start = false, needs = []) => ({ aim, has, landmark, start, needs });

test('takes guide passives in order and does not use an off-guide shortcut', () => {
    const nodes = [point(null, null, false, true), point(0, 0), point(0, null), point(0, null, true), point(null, 0), point(0, null, true)];
    assert.deepEqual(nextOnGuide(nodes, [[1, 4], [0, 2], [1, 3], [2, 5, 4], [0, 3], [3]]), [2, 3]);
});

test('does not cross from one weapon set to another or use a locked passive', () => {
    const nodes = [point(null, null, false, true), point(1, 1), point(2, null, true), point(1, null, true, false, [2]), point(1, null, true)];
    assert.deepEqual(nextOnGuide(nodes, [[1], [0, 2, 3, 4], [1], [1], [1]]), [4]);
});
