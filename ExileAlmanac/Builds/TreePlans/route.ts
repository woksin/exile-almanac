/**
 * The fewest points that join every wanted passive to what is already taken: a Steiner tree with the points on the passives.
 * Everything taken counts as one place, "here", so a route may leave from any of it.
 */
export interface Graph {
    /** The passives each passive is joined to, by position. */
    neighbours: number[][];
    /** What each passive costs: 1, or 0 when it is already taken but hangs loose. */
    cost: ArrayLike<number>;
    /** Passives no route may walk through. */
    blocked: ArrayLike<number | boolean>;
    /** Passives a route can start from. */
    here: number[];
}

export interface Route {
    /** The passives on the route that are not here already, the wanted ones included. */
    passives: number[];
    points: number;
    /** Whether this is certain to be the shortest there is. */
    exact: boolean;
    unreachable: number[];
}

/** Every wanted passive more makes the exact answer three times as slow. */
export const mostExact = 8;
const groupSize = 5;
const far = 0x3fffffff;

/** Points and origins of trees that end in each passive. An origin is the passive a tree grew from, or -1 for none. */
interface Trees { points: Int32Array; origins: Int32Array }

const noTrees = (size: number): Trees => ({ points: new Int32Array(size).fill(far), origins: new Int32Array(size).fill(-1) });

/** Lets trees grow a passive at a time. A passive costs nothing or one point, so one ring of equal points follows another. */
const grow = (graph: Graph, { points, origins }: Trees, limit: number) => {
    const rings: number[][] = [];
    points.forEach((reached, passive) => { if (reached <= limit) (rings[reached] ??= []).push(passive); });
    const step = (from: number, to: number) => {
        const reached = points[from] + graph.cost[to];
        if (graph.blocked[to] || reached > limit || reached >= points[to]) return;
        points[to] = reached;
        origins[to] = from;
        (rings[reached] ??= []).push(to);
    };
    for (let distance = 0; distance < rings.length; distance++) {
        // The ring itself gets longer when a passive costs nothing.
        for (const passive of rings[distance] ?? []) {
            if (points[passive] === distance) for (const other of graph.neighbours[passive]) step(passive, other);
        }
    }
};

/** The points from here to every passive, the passive included, and the passive to come from. */
export const distances = (graph: Graph, from: Iterable<number>) => {
    const trees = noTrees(graph.neighbours.length);
    for (const passive of from) trees.points[passive] = 0;
    grow(graph, trees, far - 1);
    return trees;
};

const pointsOf = (graph: Graph, passives: Iterable<number>) => {
    let points = 0;
    for (const passive of passives) points += graph.cost[passive];
    return points;
};

/** Joins the nearest wanted passive, then the one nearest to all that, and so on. */
const nearestFirst = (graph: Graph, here: Iterable<number>, wanted: number[]) => {
    const joined = new Set(here);
    const added = new Set<number>();
    const left = new Set(wanted.filter(passive => !joined.has(passive)));
    while (left.size > 0) {
        const { points, origins } = distances(graph, joined);
        const nearest = [...left].reduce((best, passive) => points[passive] < points[best] ? passive : best);
        for (let passive = nearest; !joined.has(passive); passive = origins[passive]) {
            joined.add(passive);
            added.add(passive);
            left.delete(passive);
        }
    }
    return added;
};

/** Joins the trees of two parts of a group where they meet. An origin below -1 tells which part it was. */
const meet = (graph: Graph, trees: Trees[], group: number) => {
    const met = noTrees(graph.neighbours.length);
    const lowest = group & -group;
    for (let part = (group - 1) & group; part > 0; part = (part - 1) & group) {
        // Each pair of parts comes by twice: only the one with the lowest passive is looked at.
        if (!(part & lowest)) continue;
        const [one, other] = [trees[part].points, trees[group ^ part].points];
        for (let passive = 0; passive < one.length; passive++) {
            const sum = one[passive] + other[passive] - graph.cost[passive];
            if (sum < met.points[passive]) { met.points[passive] = sum; met.origins[passive] = -2 - part; }
        }
    }
    return met;
};

/** The passives of the tree for a group that ends in a passive, without position 0. */
const passivesOf = (trees: Trees[], group: number, end: number, found = new Set<number>()): Set<number> => {
    let passive = end;
    for (;;) {
        if (passive !== 0) found.add(passive);
        const origin = trees[group].origins[passive];
        if (origin === -1) return found;
        if (origin < -1) {
            passivesOf(trees, -2 - origin, passive, found);
            return passivesOf(trees, group ^ (-2 - origin), passive, found);
        }
        passive = origin;
    }
};

/**
 * Dreyfus and Wagner's method: the cheapest tree for every group of wanted passives that ends in every passive,
 * each made of two smaller trees that meet there, or of one that grew by a step. Trees above the limit are left out.
 * Position 0 is everything taken, where the whole tree has to end.
 */
const shortest = (graph: Graph, targets: number[], limit: number) => {
    if (targets.length === 0) return new Set<number>();
    const everyone = (1 << targets.length) - 1;
    const trees = [noTrees(0)];
    for (let group = 1; group <= everyone; group++) {
        const own = meet(graph, trees, group);
        const single = targets[Math.log2(group)];
        if (single !== undefined) own.points[single] = graph.cost[single];
        grow(graph, own, limit);
        trees.push(own);
    }
    return trees[everyone].points[0] > limit ? undefined : passivesOf(trees, everyone, 0);
};

/** Everything taken as one passive: position 0. */
const joinHere = (graph: Graph, here: ReadonlySet<number>) => {
    const numbers = new Int32Array(graph.neighbours.length).fill(-1);
    const original = [-1];
    graph.neighbours.forEach((_, passive) => {
        if (here.has(passive)) numbers[passive] = 0;
        else if (!graph.blocked[passive]) { numbers[passive] = original.length; original.push(passive); }
    });
    const around = new Set<number>();
    const neighbours = original.map((passive, number) => number === 0 ? [] : graph.neighbours[passive].map(other => numbers[other]).filter(other => other >= 0));
    neighbours.forEach((others, number) => { if (others.includes(0)) around.add(number); });
    neighbours[0] = [...around];
    const joined: Graph = { neighbours, cost: Int32Array.from(original, passive => passive < 0 ? 0 : graph.cost[passive]), blocked: new Uint8Array(original.length), here: [0] };
    return { joined, numbers, original };
};

const solve = (graph: Graph, here: ReadonlySet<number>, wanted: number[], limit: number) => {
    const { joined, numbers, original } = joinHere(graph, here);
    const found = shortest(joined, wanted.map(passive => numbers[passive]), limit);
    return found && new Set([...found].map(number => original[number]));
};

/** The part of a route that the wanted passives still need: loose ends are cut off until none is left. */
const prune = (graph: Graph, here: ReadonlySet<number>, passives: Set<number>, wanted: ReadonlySet<number>) => {
    const left = new Set(passives);
    const ends = [...left];
    for (const passive of ends) {
        if (!left.has(passive) || wanted.has(passive)) continue;
        const joined = graph.neighbours[passive].filter(other => left.has(other) || here.has(other));
        if (joined.length > 1) continue;
        left.delete(passive);
        ends.push(...joined.filter(other => left.has(other)));
    }
    return left;
};

/** Lifts a few wanted passives that lie together off the route, and puts them back in the shortest way. */
const improve = (graph: Graph, here: ReadonlySet<number>, wanted: number[], first: Set<number>) => {
    let best = first;
    const apart = new Map(wanted.map(passive => [passive, distances(graph, [passive]).points]));
    for (let better = true, round = 0; better && round < 3; round++) {
        better = false;
        for (const passive of wanted) {
            const group = [...wanted].sort((a, b) => apart.get(passive)![a] - apart.get(passive)![b]).slice(0, groupSize);
            const rest = prune(graph, here, best, new Set(wanted.filter(other => !group.includes(other))));
            const limit = pointsOf(graph, best) - pointsOf(graph, rest) - 1;
            const again = limit < 0 ? undefined : solve(graph, new Set([...here, ...rest]), group, limit);
            if (again) { best = new Set([...rest, ...again]); better = true; }
        }
    }
    return best;
};

/** The route to every wanted passive that can be reached: exact for a few of them, a good one for more. */
export const findRoute = (graph: Graph, wanted: Iterable<number>, exactUpTo = mostExact): Route => {
    const here = new Set(graph.here);
    const { points } = distances(graph, here);
    const asked = [...new Set(wanted)].filter(passive => !here.has(passive));
    const targets = asked.filter(passive => points[passive] < far);
    const exact = targets.length <= exactUpTo;
    const quick = nearestFirst(graph, here, targets);
    const passives = exact
        ? solve(graph, here, targets, pointsOf(graph, quick) - 1) ?? quick
        : improve(graph, here, targets, prune(graph, here, quick, new Set(targets)));
    return { passives: [...passives], points: pointsOf(graph, passives), exact, unreachable: asked.filter(passive => points[passive] >= far) };
};

/** The nearest wanted point and the points to take in order. Passives at the same distance keep the wanted order. */
export const nearestPath = (graph: Graph, wanted: Iterable<number>) => {
    if (graph.here.length === 0) return [];
    const { points, origins } = distances(graph, graph.here);
    let nearest = -1;
    let fewest = far;
    for (const node of wanted) {
        if (points[node] > 0 && points[node] < fewest) { nearest = node; fewest = points[node]; }
    }
    const path: number[] = [];
    for (let node = nearest; node >= 0 && origins[node] >= 0; node = origins[node]) {
        if (graph.cost[node]) path.push(node);
    }
    return path.reverse();
};
