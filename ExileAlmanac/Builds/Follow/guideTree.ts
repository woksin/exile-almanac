import { buildScene, Kind, type TreeData } from '../Growing/tree';
import type { GrownTree } from '../Growing/Growing';
import type { FollowProgress } from './Progress/Progress';
import { nextOnGuide } from './nextOnGuide';

export const guideTree = (tree: TreeData, progress: FollowProgress) => {
    const { guide } = progress.build;
    const stage = guide.stages[progress.shownStage];
    const known = progress.tree;
    const snapshot = { class: guide.class, ascendancy: guide.ascendancy, passives: stage.passives } as GrownTree;
    const current = { class: progress.class || guide.class, ascendancy: progress.ascendancy, passives: known?.allocated ?? [] } as GrownTree;
    const scene = buildScene(tree, snapshot, current);
    const own = buildScene(tree, current);
    const positions = new Map(scene.nodes.map((node, index) => [node.id, index]));
    const neighbours: number[][] = scene.nodes.map(() => []);
    for (const { from, to } of scene.links) {
        const left = positions.get(from.id)!;
        const right = positions.get(to.id)!;
        neighbours[left].push(right);
        neighbours[right].push(left);
    }
    const byId = new Map(own.nodes.map(node => [node.id, node]));
    // The log knows only the spot used by an attribute passive, and not which attribute or weapon set was selected.
    const start = tree.classes[guide.class]?.start;
    const points = scene.nodes.map(node => {
        const ordinary = !node.ascendancy && node.kind !== Kind.start;
        const had = byId.get(node.id);
        return {
            aim: ordinary && (node.state === 'kept' || node.state === 'added') ? node.weaponSet : null,
            has: ordinary && had?.state === 'kept' ? had.weaponSet : null,
            start: node.id === start,
            landmark: node.kind === Kind.notable || node.kind === Kind.keystone,
            needs: (tree.needs[node.id] ?? []).map(id => positions.get(id) ?? -1)
        };
    });
    const sameClass = progress.class === guide.class;
    // A kept node in the wrong set can require taking it again; for log guesses, only route on ordinary shared choices.
    const route = known && sameClass && scene.unknown === 0 &&
        (!known.treeVersion || !stage.treeVersion || known.fromLog || known.treeVersion === stage.treeVersion)
        ? nextOnGuide(points.map(point => known.fromLog && point.aim ? { ...point, aim: null } : point), neighbours).map(index => scene.nodes[index]) : [];
    return { scene, route };
};
