import type { GrownTree } from './Growing';

/** The kinds of passive, numbered as in Data/make-passive-tree.py. */
export const Kind = { small: 0, notable: 1, keystone: 2, jewelSocket: 3, start: 4 } as const;
export const kindNames = ['Small passive', 'Notable', 'Keystone', 'Jewel socket', 'Start'];

type Words = [kind: number, name: number, stats: number];
type Replacements = Record<string, number | undefined>;

/** The bundled tree. Data/make-passive-tree.py describes its short rows. */
export interface TreeData {
    patch: string;
    commit: string;
    classes: Record<string, { start: number; over: Replacements; ascendancies: Record<string, { id: string; over: Replacements } | undefined> } | undefined>;
    overrides: Record<string, Words | undefined>;
    /** Passives that stay locked until others are allocated. */
    needs: Record<string, number[] | undefined>;
    nodes: [number: number, x: number, y: number, kind: number, name: number, stats: number, ascendancy: string | 0, only: string | 0][];
    links: ([from: number, to: number] | [from: number, to: number, x: number, y: number])[];
    texts: string[];
}

let loading: Promise<TreeData> | undefined;

/** The tree is half a megabyte, so it is only fetched when somebody opens it. */
export const loadTree = () => {
    loading ??= fetch(new URL('../Data/passive-tree.json', import.meta.url)).then(response => {
        if (!response.ok) throw new Error(`The passive tree answered ${response.status}`);
        return response.json() as Promise<TreeData>;
    });
    loading.catch(() => { loading = undefined; });
    return loading;
};

export type NodeState = 'free' | 'kept' | 'added' | 'removed';

export interface TreeNode {
    id: number;
    x: number;
    y: number;
    kind: number;
    name: string;
    stats: string[];
    ascendancy: boolean;
    state: NodeState;
    /** The weapon set it counts for alone, or 0 for both. */
    weaponSet: number;
    /** The number of the passive the class sees here, when that is another one, or 0. */
    otherId: number;
    /** In a plan: taken, but no longer joined to the rest. */
    loose?: boolean;
    /** In a plan: one the player is after. */
    wanted?: boolean;
}

export interface TreeLink {
    from: TreeNode;
    to: TreeNode;
    /** The middle of the circle it follows, or nothing for a straight line. */
    centre?: { x: number; y: number };
}

export interface Scene {
    nodes: TreeNode[];
    links: TreeLink[];
    counts: Record<Exclude<NodeState, 'free'>, number>;
    /** Passives that only count for another weapon set than before. */
    moved: number;
    /** Numbers in the build that the bundled tree does not have. */
    unknown: number;
    /** The same for the version it is compared with. */
    unknownBefore: number;
    /** Taken in an ascendancy that is not the one drawn. */
    elsewhere: number;
}

const ascendancyOf = (tree: TreeData, version: GrownTree) => tree.classes[version.class]?.ascendancies[version.ascendancy];

/** Where each passive of a version lies. A code can name a passive or the one that takes its place for a class; both lie in the same spot. */
const placesOf = (tree: TreeData, known: Set<number>, version: GrownTree | undefined) => {
    const taken = new Map<number, number>();
    let unknown = 0;
    if (!version) return { taken, unknown };
    const spots = new Map<number, number>();
    for (const over of [tree.classes[version.class]?.over, ascendancyOf(tree, version)?.over]) {
        for (const [spot, replacement] of Object.entries(over ?? {})) spots.set(replacement!, Number(spot));
    }
    for (const passive of version.passives) {
        const spot = known.has(passive.id) ? passive.id : spots.get(passive.id);
        if (spot === undefined || !known.has(spot)) unknown++;
        else taken.set(spot, passive.weaponSet);
    }
    return { taken, unknown };
};

/** What to draw for a version, and how it differs from another one when there is one to compare with. */
export const buildScene = (tree: TreeData, version: GrownTree, before?: GrownTree): Scene => {
    const known = new Set(tree.nodes.map(node => node[0]));
    const now = placesOf(tree, known, version);
    const old = placesOf(tree, known, before);
    const own = ascendancyOf(tree, version);
    const over = { ...tree.classes[version.class]?.over, ...own?.over };
    // Without a name the almanac knows, the passives themselves tell which ascendancy it is.
    const shown = own?.id ?? tree.nodes.find(node => node[6] && node[3] !== Kind.start && now.taken.has(node[0]))?.[6];
    const scene: Scene = { nodes: [], links: [], counts: { kept: 0, added: 0, removed: 0 }, moved: 0, unknown: now.unknown, unknownBefore: old.unknown, elsewhere: 0 };
    const drawn = tree.nodes.map(([id, x, y, baseKind, baseName, baseStats, ascendancy, only]) => {
        const isTaken = now.taken.has(id);
        const wasTaken = old.taken.has(id);
        if (ascendancy && ascendancy !== shown) {
            if ((isTaken || wasTaken) && baseKind !== Kind.start) scene.elsewhere++;
            return undefined;
        }
        if (only && only !== shown && !isTaken && !wasTaken) return undefined;
        const [kind, name, stats] = tree.overrides[over[id] ?? ''] ?? [baseKind, baseName, baseStats];
        const state = isTaken ? before && !wasTaken ? 'added' : 'kept' : wasTaken ? 'removed' : 'free';
        const weaponSet = (isTaken ? now : old).taken.get(id) ?? 0;
        if (state !== 'free' && kind !== Kind.start) scene.counts[state]++;
        if (isTaken && wasTaken && old.taken.get(id) !== weaponSet) scene.moved++;
        const node: TreeNode = { id, x, y, kind, name: tree.texts[name], stats: tree.texts[stats].split('\n').filter(Boolean), ascendancy: !!ascendancy, state, weaponSet, otherId: over[id] ?? 0 };
        scene.nodes.push(node);
        return node;
    });
    for (const [from, to, x, y] of tree.links) {
        const [a, b] = [drawn[from], drawn[to]];
        if (a && b) scene.links.push({ from: a, to: b, centre: x === undefined || y === undefined ? undefined : { x, y } });
    }
    return scene;
};

/** The passives whose name, or one of whose stats, holds every word, those taken first. */
export const search = (nodes: TreeNode[], text: string) => {
    const words = text.toLowerCase().split(/\s+/).filter(Boolean);
    if (words.join('').length < 2) return [];
    const holds = (line: string) => words.every(word => line.toLowerCase().includes(word));
    return nodes
        .filter(node => node.kind !== Kind.start && (holds(node.name) || node.stats.some(holds)))
        .sort((a, b) => Number(a.state === 'free') - Number(b.state === 'free') || b.kind - a.kind || a.name.localeCompare(b.name));
};
