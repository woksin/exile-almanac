import { type KeyboardEvent, type PointerEvent, type Ref, useCallback, useEffect, useImperativeHandle, useLayoutEffect, useRef, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { draw, nodeAt, type Size, takenPart, toScreen, type View, wholeTree, zoomAt } from './drawing';
import { kindNames, Kind, type Scene, type TreeNode } from './tree';

export interface TreeHandle { show: (node: TreeNode) => void }

interface TreeCanvasProps {
    scene: Scene;
    label: string;
    matches: ReadonlySet<TreeNode>;
    patchMarks?: ReadonlySet<TreeNode>;
    selected?: TreeNode;
    onSelect: (node: TreeNode | undefined) => void;
    ref?: Ref<TreeHandle>;
}

const stateNames = { free: 'Not taken', kept: 'Taken', added: 'Added', removed: 'Removed' };

export const describeNode = (node: TreeNode) => [
    node.ascendancy && node.kind !== Kind.start ? `${kindNames[node.kind]} of the ascendancy` : kindNames[node.kind],
    node.kind !== Kind.start && stateNames[node.state].toLowerCase(), node.weaponSet > 0 && `for weapon set ${node.weaponSet} only`,
    node.wanted && 'wanted', node.loose && 'hangs loose'
].filter(Boolean).join(', ');

const furthest = (scene: Scene, size: Size) => wholeTree(scene, size).scale * 0.8;

/** The tree itself: drag to move, wheel (once clicked) or pinch to zoom. It draws once per change and is still otherwise. */
export const TreeCanvas = ({ scene, label, matches, patchMarks, selected, onSelect, ref }: TreeCanvasProps) => {
    const canvas = useRef<HTMLCanvasElement>(null);
    const tip = useRef<HTMLDivElement>(null);
    const view = useRef<View | undefined>(undefined);
    const size = useRef<Size>({ width: 0, height: 0 });
    const frame = useRef(0);
    const glide = useRef(0);
    const pointers = useRef(new Map<number, { x: number; y: number }>());
    const travelled = useRef(0);
    const [hovered, setHovered] = useState<TreeNode>();
    // A node belongs to the scene it was made for, so look it up again after a change of version.
    const current = (node: TreeNode | undefined) => node && scene.nodes.find(candidate => candidate.id === node.id);
    const chosen = current(selected);
    const told = current(hovered) ?? chosen;
    const paint = useRef<(() => void) | undefined>(undefined);

    const redraw = useCallback(() => {
        cancelAnimationFrame(frame.current);
        frame.current = requestAnimationFrame(() => paint.current?.());
    }, []);

    useLayoutEffect(() => {
        paint.current = () => {
            if (!canvas.current || size.current.width === 0) return;
            view.current ??= patchMarks ? wholeTree(scene, size.current) : takenPart(scene, size.current);
            draw(canvas.current, scene, view.current, size.current, { matches, patchMarks, selected: chosen });
            if (!tip.current || !told) return;
            const point = toScreen(told, view.current, size.current);
            const [width, height] = [tip.current.offsetWidth, tip.current.offsetHeight];
            const below = point.y + 20 + height < size.current.height || point.y < size.current.height / 2;
            const left = Math.max(6, Math.min(point.x - width / 2, size.current.width - width - 6));
            tip.current.style.transform = `translate(${left}px, ${Math.max(6, below ? point.y + 20 : point.y - height - 20)}px)`;
            tip.current.style.visibility = point.x < 0 || point.y < 0 || point.x > size.current.width || point.y > size.current.height ? 'hidden' : 'visible';
        };
        redraw();
    }, [scene, matches, patchMarks, chosen, told, redraw]);

    const move = useCallback((next: View) => {
        cancelAnimationFrame(glide.current);
        view.current = next;
        redraw();
    }, [redraw]);

    const glideTo = useCallback((target: View) => {
        const from = view.current;
        if (!from || window.matchMedia('(prefers-reduced-motion: reduce)').matches) { move(target); return; }
        cancelAnimationFrame(glide.current);
        const began = performance.now();
        const step = (now: number) => {
            const part = Math.min(1, Math.max(0, now - began) / 260);
            const eased = 1 - (1 - part) ** 3;
            view.current = { x: from.x + (target.x - from.x) * eased, y: from.y + (target.y - from.y) * eased, scale: from.scale * (target.scale / from.scale) ** eased };
            paint.current?.();
            if (part < 1) glide.current = requestAnimationFrame(step);
        };
        glide.current = requestAnimationFrame(step);
    }, [move]);

    useImperativeHandle(ref, () => ({
        show: node => glideTo({ x: node.x, y: node.y, scale: Math.max(view.current?.scale ?? 0, 0.11) })
    }), [glideTo]);

    const zoom = (factor: number) => {
        if (view.current) glideTo(zoomAt(view.current, factor, furthest(scene, size.current), { x: size.current.width / 2, y: size.current.height / 2 }, size.current));
    };

    useEffect(() => {
        const element = canvas.current!;
        const measure = new ResizeObserver(([entry]) => {
            size.current = { width: entry.contentRect.width, height: entry.contentRect.height };
            redraw();
        });
        measure.observe(element);
        return () => { measure.disconnect(); cancelAnimationFrame(frame.current); cancelAnimationFrame(glide.current); };
    }, [redraw]);

    useEffect(() => {
        const element = canvas.current!;
        // React listens to the wheel without the right to stop the page from scrolling, so this one is added by hand.
        const turn = (event: WheelEvent) => {
            // Someone on the way down the page should not get stuck here: a click on the tree, or Ctrl, is asked for first.
            if (!view.current || (!event.ctrlKey && document.activeElement !== element)) return;
            const pixels = event.deltaY * (event.deltaMode === 1 ? 32 : event.deltaMode === 2 ? 400 : 1);
            const next = zoomAt(view.current, Math.exp(-Math.max(-240, Math.min(240, pixels)) * (event.ctrlKey ? 0.01 : 0.002)), furthest(scene, size.current), { x: event.offsetX, y: event.offsetY }, size.current);
            // At either end of the zoom the page scrolls on.
            if (next.scale === view.current.scale && !event.ctrlKey) return;
            event.preventDefault();
            move(next);
        };
        element.addEventListener('wheel', turn, { passive: false });
        return () => element.removeEventListener('wheel', turn);
    }, [scene, move]);

    const at = (event: PointerEvent) => {
        const box = canvas.current!.getBoundingClientRect();
        return { x: event.clientX - box.left, y: event.clientY - box.top };
    };
    const find = (event: PointerEvent) => view.current && nodeAt(scene, view.current, size.current, at(event), event.pointerType === 'mouse' ? 5 : 16);

    const pressed = (event: PointerEvent<HTMLCanvasElement>) => {
        if (event.button !== 0) return;
        if (pointers.current.size === 0) travelled.current = 0;
        event.currentTarget.setPointerCapture(event.pointerId);
        pointers.current.set(event.pointerId, at(event));
    };
    const moved = (event: PointerEvent<HTMLCanvasElement>) => {
        const before = pointers.current.get(event.pointerId);
        if (!before) { if (event.pointerType === 'mouse') setHovered(find(event)); return; }
        const after = at(event);
        const other = [...pointers.current].find(([id]) => id !== event.pointerId)?.[1];
        pointers.current.set(event.pointerId, after);
        travelled.current += Math.hypot(after.x - before.x, after.y - before.y);
        if (!view.current || (!other && travelled.current < 5)) return;
        if (!other) {
            move({ ...view.current, x: view.current.x - (after.x - before.x) / view.current.scale, y: view.current.y - (after.y - before.y) / view.current.scale });
            return;
        }
        const [middleBefore, middleAfter] = [before, after].map(point => ({ x: (point.x + other.x) / 2, y: (point.y + other.y) / 2 }));
        const factor = Math.hypot(after.x - other.x, after.y - other.y) / Math.max(1, Math.hypot(before.x - other.x, before.y - other.y));
        const next = zoomAt(view.current, factor, furthest(scene, size.current), middleBefore, size.current);
        move({ ...next, x: next.x - (middleAfter.x - middleBefore.x) / next.scale, y: next.y - (middleAfter.y - middleBefore.y) / next.scale });
        travelled.current += 5;
    };
    const released = (event: PointerEvent<HTMLCanvasElement>) => {
        if (pointers.current.delete(event.pointerId) && pointers.current.size === 0 && event.type === 'pointerup' && travelled.current < 5) onSelect(find(event));
    };

    const keyed = (event: KeyboardEvent) => {
        if (!view.current || event.ctrlKey || event.metaKey || event.altKey) return;
        const step = 60 / view.current.scale;
        const ways: Record<string, () => void> = {
            ArrowLeft: () => move({ ...view.current!, x: view.current!.x - step }), ArrowRight: () => move({ ...view.current!, x: view.current!.x + step }),
            ArrowUp: () => move({ ...view.current!, y: view.current!.y - step }), ArrowDown: () => move({ ...view.current!, y: view.current!.y + step }),
            '+': () => zoom(1.5), '=': () => zoom(1.5), '-': () => zoom(1 / 1.5), '0': () => glideTo(takenPart(scene, size.current)), Escape: () => onSelect(undefined)
        };
        if (!ways[event.key]) return;
        event.preventDefault();
        ways[event.key]();
    };

    return (
        <div>
            <div className='tree-view'>
                <canvas ref={canvas} role='img' tabIndex={0} aria-label={label} onKeyDown={keyed} onPointerDown={pressed} onPointerMove={moved}
                    onPointerUp={released} onPointerCancel={released} onPointerLeave={() => setHovered(undefined)} />
                {told && (
                    <div ref={tip} className='tree-tip' aria-hidden='true'>
                        <strong>{told.name}</strong>
                        <small>{describeNode(told)}</small>
                        {told.stats.map(stat => <span key={stat}>{stat}</span>)}
                        {told.stats.length === 0 && (told.kind === Kind.small || told.kind === Kind.notable) && <span>The export gives no stats for this one.</span>}
                    </div>
                )}
            </div>
            <div className='tree-tools'>
                <Button size='small' variant='outline' tone='neutral' label='Zoom in' onClick={() => zoom(1.7)} />
                <Button size='small' variant='outline' tone='neutral' label='Zoom out' onClick={() => zoom(1 / 1.7)} />
                <Button size='small' variant='outline' tone='neutral' label='Fit what is taken' onClick={() => glideTo(takenPart(scene, size.current))} />
                <Button size='small' variant='outline' tone='neutral' label='Whole tree' onClick={() => glideTo(wholeTree(scene, size.current))} />
                <span className='quiet'>Click the tree and scroll to zoom, drag to move. On a touch screen, use two fingers.</span>
            </div>
        </div>
    );
};
