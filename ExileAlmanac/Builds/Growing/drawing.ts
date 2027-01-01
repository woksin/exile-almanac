import { Kind, type NodeState, type Scene, type TreeNode } from './tree';

/** The point of the tree in the middle of the canvas, and how many pixels a unit of the tree takes. */
export interface View { x: number; y: number; scale: number }
export interface Size { width: number; height: number }
export interface Marks { matches: ReadonlySet<TreeNode>; patchMarks?: ReadonlySet<TreeNode>; selected?: TreeNode }

export const closest = 0.5;
const radii = { [Kind.small]: 34, [Kind.notable]: 56, [Kind.keystone]: 80, [Kind.jewelSocket]: 58, [Kind.start]: 80 } as Record<number, number>;
// From afar a dot would be less than a pixel, so it keeps a smallest size. What is taken stays the easiest to see.
const smallest = { free: [0.8, 1.3, 2.2, 1.6, 2], taken: [2.4, 3.8, 5.5, 4, 4] };

const radiusOf = (node: TreeNode, scale: number) =>
    Math.max(radii[node.kind] * scale, (node.state === 'free' ? smallest.free : smallest.taken)[node.kind]);

const colours = (element: Element) => {
    const style = getComputedStyle(element);
    const token = (name: string) => style.getPropertyValue(`--${name}`).trim();
    return { back: token('ink-0'), link: token('ink-3'), free: token('rule-strong'), kept: token('verdigris'), added: token('brass'), removed: token('vermilion'), mark: token('chalk') };
};

const bounds = (nodes: TreeNode[]) => nodes.reduce(
    (box, node) => ({ left: Math.min(box.left, node.x), right: Math.max(box.right, node.x), top: Math.min(box.top, node.y), bottom: Math.max(box.bottom, node.y) }),
    { left: Infinity, right: -Infinity, top: Infinity, bottom: -Infinity });

const around = (nodes: TreeNode[], size: Size, margin: number): View => {
    if (nodes.length === 0) return { x: 0, y: 0, scale: 0.02 };
    const box = bounds(nodes);
    return {
        x: (box.left + box.right) / 2, y: (box.top + box.bottom) / 2,
        scale: Math.min(size.width / (box.right - box.left + margin * 2), size.height / (box.bottom - box.top + margin * 2), closest / 2)
    };
};

export const wholeTree = (scene: Scene, size: Size) => around(scene.nodes, size, 500);

/** What is taken now or was before, or the whole tree when that is nothing. */
export const takenPart = (scene: Scene, size: Size) => {
    const taken = scene.nodes.filter(node => node.state !== 'free');
    return taken.length > 0 ? around(taken, size, 500) : wholeTree(scene, size);
};

export const toScreen = (node: { x: number; y: number }, view: View, size: Size) =>
    ({ x: (node.x - view.x) * view.scale + size.width / 2, y: (node.y - view.y) * view.scale + size.height / 2 });

/** The same view after a zoom that leaves one point of the canvas where it is. */
export const zoomAt = (view: View, factor: number, furthest: number, at: { x: number; y: number }, size: Size): View => {
    const scale = Math.min(closest, Math.max(furthest, view.scale * factor));
    const [dx, dy] = [at.x - size.width / 2, at.y - size.height / 2];
    return { x: view.x + dx / view.scale - dx / scale, y: view.y + dy / view.scale - dy / scale, scale };
};

/** The passive nearest a point, within reach of a mouse or a finger. */
export const nodeAt = (scene: Scene, view: View, size: Size, at: { x: number; y: number }, reach: number) => {
    let found: TreeNode | undefined;
    let nearest = Infinity;
    for (const node of scene.nodes) {
        const point = toScreen(node, view, size);
        const distance = Math.hypot(point.x - at.x, point.y - at.y) - radiusOf(node, view.scale);
        if (distance < reach && distance < nearest) [found, nearest] = [node, distance];
    }
    return found;
};

const addShape = (path: Path2D, node: TreeNode, x: number, y: number, radius: number) => {
    if (node.kind === Kind.keystone || node.kind === Kind.jewelSocket) {
        // A keystone is a diamond and a jewel socket a square, so they are not only larger dots.
        const corners = node.kind === Kind.keystone ? [[0, -1.2], [1.2, 0], [0, 1.2], [-1.2, 0]] : [[-0.85, -0.85], [0.85, -0.85], [0.85, 0.85], [-0.85, 0.85]];
        corners.forEach(([dx, dy], index) => { if (index === 0) path.moveTo(x + dx * radius, y + dy * radius); else path.lineTo(x + dx * radius, y + dy * radius); });
        path.closePath();
    } else addCircle(path, x, y, radius);
};

const addCircle = (path: Path2D, x: number, y: number, radius: number) => {
    path.moveTo(x + radius, y);
    path.arc(x, y, radius, 0, Math.PI * 2);
};

const states: NodeState[] = ['free', 'removed', 'kept', 'added'];
const each = <T,>(make: () => T) => Object.fromEntries(states.map(state => [state, make()])) as Record<NodeState, T>;

export const draw = (canvas: HTMLCanvasElement, scene: Scene, view: View, size: Size, marks: Marks) => {
    const context = canvas.getContext('2d');
    if (!context) return;
    const density = window.devicePixelRatio || 1;
    const [width, height] = [Math.round(size.width * density), Math.round(size.height * density)];
    if (canvas.width !== width || canvas.height !== height) Object.assign(canvas, { width, height });
    const colour = colours(canvas);
    context.setTransform(density, 0, 0, density, 0, 0);
    context.fillStyle = colour.back;
    context.fillRect(0, 0, size.width, size.height);
    const screen = (point: { x: number; y: number }) => toScreen(point, view, size);
    const visible = (points: { x: number; y: number }[], margin: number) =>
        points.some(point => point.x > -margin && point.y > -margin && point.x < size.width + margin && point.y < size.height + margin);

    const lines = each(() => new Path2D());
    for (const { from, to, centre } of scene.links) {
        const [a, b] = [screen(from), screen(to)];
        const middle = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 };
        if (!visible([a, b, middle], 40)) continue;
        // A link is taken when both ends are. One that lost an end was removed, and one that got an end was added.
        const ends = [from.state, to.state];
        const path = lines[ends.includes('free') ? 'free' : ends.includes('removed') ? 'removed' : ends.includes('added') ? 'added' : 'kept'];
        path.moveTo(a.x, a.y);
        if (!centre) { path.lineTo(b.x, b.y); continue; }
        const middleOfCircle = screen(centre);
        const start = Math.atan2(from.y - centre.y, from.x - centre.x);
        const end = Math.atan2(to.y - centre.y, to.x - centre.x);
        const turn = (end - start + Math.PI * 4) % (Math.PI * 2);
        path.arc(middleOfCircle.x, middleOfCircle.y, Math.hypot(from.x - centre.x, from.y - centre.y) * view.scale, start, end, turn > Math.PI);
    }
    const thick = Math.min(5, Math.max(1.6, 18 * view.scale));
    for (const state of states) {
        context.strokeStyle = state === 'free' ? colour.link : colour[state];
        context.lineWidth = state === 'free' ? Math.max(0.6, thick / 2.5) : state === 'added' ? thick * 1.4 : thick;
        context.setLineDash(state === 'removed' ? [4, 4] : []);
        context.stroke(lines[state]);
    }
    context.setLineDash([]);

    const dots = each(() => new Path2D());
    const starts = new Path2D();
    const rings = new Path2D();
    const crosses = new Path2D();
    const loose = new Path2D();
    const matches = new Path2D();
    const patchChanges = new Path2D();
    for (const node of scene.nodes) {
        const { x, y } = screen(node);
        if (!visible([{ x, y }], 50)) continue;
        const radius = radiusOf(node, view.scale);
        if (node.kind === Kind.start) addCircle(starts, x, y, radius);
        else addShape(dots[node.state], node, x, y, radius);
        if (node.state === 'added') addCircle(rings, x, y, radius * 1.3 + 2.5);
        if (node.wanted) addCircle(rings, x, y, radius * 1.3 + 6.5);
        if (node.loose) addCircle(loose, x, y, radius * 1.3 + 3);
        if (node.state === 'removed') {
            const arm = radius * 0.9 + 1;
            crosses.moveTo(x - arm, y - arm); crosses.lineTo(x + arm, y + arm);
            crosses.moveTo(x + arm, y - arm); crosses.lineTo(x - arm, y + arm);
        }
        if (marks.patchMarks?.has(node)) {
            const side = radius * 1.3 + 5;
            patchChanges.rect(x - side, y - side, side * 2, side * 2);
        }
        if (marks.matches.has(node)) addCircle(matches, x, y, radius * 1.3 + 5);
    }
    const stroke = (path: Path2D, style: string, lineWidth: number) => { context.strokeStyle = style; context.lineWidth = lineWidth; context.stroke(path); };
    for (const state of ['free', 'kept', 'added'] as const) {
        context.fillStyle = colour[state];
        context.fill(dots[state]);
    }
    context.fillStyle = colour.back;
    context.fill(dots.removed);
    context.fill(starts);
    stroke(starts, colour.free, 1.5);
    stroke(dots.removed, colour.removed, 1.5);
    stroke(crosses, colour.removed, 1.5);
    stroke(rings, colour.added, 1.5);
    context.setLineDash([3, 3]);
    stroke(loose, colour.removed, 2);
    stroke(patchChanges, colour.added, 2);
    context.setLineDash([]);
    stroke(matches, colour.mark, 2);
    if (marks.selected) {
        const { x, y } = screen(marks.selected);
        const half = radiusOf(marks.selected, view.scale) * 1.3 + 9;
        const frame = new Path2D();
        frame.rect(x - half, y - half, half * 2, half * 2);
        stroke(frame, colour.mark, 1.5);
    }
};
