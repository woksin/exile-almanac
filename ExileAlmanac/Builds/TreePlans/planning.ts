import type { GrownTree } from '../Growing/Growing';
import { buildScene, Kind, type Scene, type TreeData, type TreeNode } from '../Growing/tree';
import type { Graph } from './route';

/** What a plan starts from: a saved version, a kept plan or an empty tree. */
export type PlanStart = Pick<GrownTree, 'class' | 'ascendancy' | 'level' | 'passives'>;

/** The tree a plan starts from, with positions in the scene instead of numbers of passives. */
export interface Ground {
    scene: Scene;
    at: Map<number, number>;
    graph: Graph;
    /** Passives that hung loose before the plan, such as those a keystone or jewel allows. */
    looseBefore: Set<number>;
}

const isTaken = (node: TreeNode) => node.state !== 'free';

/** What is joined to the start through passives that count for the same weapon set. */
const rooted = (scene: Scene, neighbours: number[][], start: number, dropped: ReadonlySet<number>) => {
    const joined = new Set<number>();
    for (const set of [0, 1, 2]) {
        const seen = new Set([start]);
        for (const passive of seen) {
            for (const other of neighbours[passive]) {
                const node = scene.nodes[other];
                if (isTaken(node) && !dropped.has(node.id) && (node.weaponSet === 0 || node.weaponSet === set)) seen.add(other);
            }
        }
        for (const passive of seen) if (set === 0 || scene.nodes[passive]?.weaponSet === set) joined.add(passive);
    }
    return joined;
};

const looseIn = (scene: Scene, neighbours: number[][], start: number, dropped: ReadonlySet<number>) => {
    const joined = rooted(scene, neighbours, start, dropped);
    return new Set(scene.nodes.flatMap((node, index) => isTaken(node) && !node.ascendancy && node.kind !== Kind.start && !dropped.has(node.id) && !joined.has(index) ? [index] : []));
};

const grownFrom = (start: PlanStart, passives = start.passives) => ({ ...start, passives }) as GrownTree;

export const prepare = (tree: TreeData, start: PlanStart): Ground => {
    const scene = buildScene(tree, grownFrom(start));
    const at = new Map(scene.nodes.map((node, index) => [node.id, index]));
    const neighbours: number[][] = scene.nodes.map(() => []);
    for (const { from, to } of scene.links) {
        const [a, b] = [at.get(from.id)!, at.get(to.id)!];
        neighbours[a].push(b);
        neighbours[b].push(a);
    }
    const first = tree.classes[start.class]?.start;
    const has = (id: number) => { const index = at.get(id); return index !== undefined && isTaken(scene.nodes[index]); };
    const blocked = scene.nodes.map(node => node.ascendancy || (node.kind === Kind.start && node.id !== first && !isTaken(node)) || !(tree.needs[node.id] ?? []).every(has));
    const begin = at.get(first ?? -1) ?? -1;
    const graph = { neighbours, blocked, cost: [], here: begin < 0 ? [] : [begin] };
    return { scene, at, graph, looseBefore: begin < 0 ? new Set() : looseIn(scene, neighbours, begin, new Set()) };
};

/** The same tree without the dropped passives, and what hangs loose then. */
export const withoutDropped = (ground: Ground, dropped: ReadonlySet<number>) => {
    const { scene, graph } = ground;
    const now = graph.here.length === 0 ? new Set<number>() : looseIn(scene, graph.neighbours, graph.here[0], dropped);
    const loose = new Set([...now].filter(index => !ground.looseBefore.has(index)));
    const free = (node: TreeNode, index: number) => isTaken(node) && !dropped.has(node.id) && node.weaponSet === 0 && !graph.blocked[index];
    return {
        loose,
        graph: {
            ...graph,
            cost: scene.nodes.map((node, index) => free(node, index) ? 0 : 1),
            blocked: scene.nodes.map((node, index) => graph.blocked[index] || dropped.has(node.id)),
            here: [...new Set([...graph.here, ...scene.nodes.flatMap((node, index) => free(node, index) && !loose.has(index) ? [index] : [])])]
        } satisfies Graph
    };
};

/** The tree to draw: the start with the route added and the dropped passives removed. */
export const plannedScene = (tree: TreeData, start: PlanStart, ground: Ground, route: number[], dropped: ReadonlySet<number>, loose: ReadonlySet<number>, wanted: ReadonlySet<number>) => {
    const added = new Set(route.map(index => ground.scene.nodes[index].id));
    const nodeOf = (id: number) => ground.scene.nodes.find(node => node.id === id || node.otherId === id);
    const kept = dropped.size === 0 ? start.passives : start.passives.filter(passive => !dropped.has(nodeOf(passive.id)?.id ?? 0));
    const passives = [...kept.filter(passive => !added.has(passive.id)), ...[...added].map(id => ({ id, weaponSet: 0 }))];
    const scene = buildScene(tree, grownFrom(start, passives), grownFrom(start));
    const looseIds = new Set([...loose].filter(index => !added.has(ground.scene.nodes[index].id)).map(index => ground.scene.nodes[index].id));
    for (const node of scene.nodes) {
        node.loose = looseIds.has(node.id);
        node.wanted = wanted.has(node.id);
    }
    return scene;
};
