import { nearestPath } from '../TreePlans/route.ts';

export interface GuidePoint {
    /** The set it is allocated for in the guide or in the character, or null when not allocated. */
    aim: number | null;
    has: number | null;
    start: boolean;
    landmark: boolean;
    /** Other points that unlock this one, by position. */
    needs: number[];
}

/** Finds a route through the guide only, with the tree start and shared passives already taken as possible origins. */
export const nextOnGuide = (nodes: GuidePoint[], neighbours: number[][]) => {
    let best: number[] = [];
    const sets = new Set(nodes.flatMap(node => node.aim === null ? [] : [node.aim]));
    const fits = (value: number | null, set: number) => value === 0 || value === set;
    for (const set of sets) {
        const taken = (node: GuidePoint) => node.start || fits(node.has, set);
        const blocked = nodes.map(node => !node.start && (!fits(node.aim, set) || !node.needs.every(index => index >= 0 && taken(nodes[index]))));
        const here = nodes.flatMap((node, index) => !blocked[index] && taken(node) ? [index] : []);
        const cost = nodes.map(node => taken(node) ? 0 : 1);
        const wanted = nodes.flatMap((node, index) => !blocked[index] && node.landmark && node.aim === set && !taken(node) ? [index] : []);
        const path = nearestPath({ neighbours, blocked, here, cost }, wanted);
        if (path.length > 0 && (best.length === 0 || path.length < best.length)) best = path;
    }
    return best;
};
