import { useMemo, useRef, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { formatWhole } from '../../Ui/format';
import type { GrownTree } from '../Growing/Growing';
import { Kind, type TreeData, type TreeNode } from '../Growing/tree';
import { TreeCanvas, type TreeHandle } from '../Growing/TreeCanvas';
import { FindPassives } from './FindPassives';
import { KeepForm } from './KeepForm';
import { KeptPlans } from './KeptPlans';
import type { TreePlan } from './Listing';
import { type PlanStart, plannedScene, prepare, withoutDropped } from './planning';
import { PlanTotals } from './PlanTotals';
import { distances } from './route';
import { useRoute } from './useRoute';

const points = (count: number) => `${formatWhole(count)} ${count === 1 ? 'point' : 'points'}`;
const passives = (count: number) => `${formatWhole(count)} ${count === 1 ? 'passive' : 'passives'}`;
const none: number[] = [];

interface PlannerProps { character: string; tree: TreeData; versions: GrownTree[]; from?: GrownTree }

/** Pick passives, see the shortest way to them, and keep that as a plan. */
export const Planner = ({ character, tree, versions, from }: PlannerProps) => {
    const classes = Object.keys(tree.classes).sort();
    const [choice, setChoice] = useState(from ? String(from.id) : versions.length > 0 ? String(versions[versions.length - 1].id) : classes[0]);
    const [opened, setOpened] = useState<TreePlan>();
    const [wanted, setWanted] = useState<number[]>(none);
    const [dropped, setDropped] = useState<number[]>(none);
    const [selected, setSelected] = useState<TreeNode>();
    const canvas = useRef<TreeHandle>(null);
    const version = versions.find(one => String(one.id) === choice);
    const grown = useMemo<PlanStart>(
        () => opened ? { class: opened.class, ascendancy: opened.ascendancy, level: opened.level, passives: opened.taken } : version ?? { class: choice, ascendancy: '', level: 0, passives: [] },
        [opened, version, choice]);
    const ground = useMemo(() => prepare(tree, grown), [tree, grown]);
    const drops = useMemo(() => new Set(dropped), [dropped]);
    const wants = useMemo(() => new Set(wanted), [wanted]);
    const now = useMemo(() => withoutDropped(ground, drops), [ground, drops]);
    const targets = useMemo(() => wanted.flatMap(id => ground.at.get(id) ?? []), [ground, wanted]);
    const { route, searching, failed } = useRoute(now.graph, targets);
    // While a new route is searched for, the one before stays, but only as long as it belongs to this tree.
    const way = useMemo(() => (route?.passives ?? none).filter(index => index < ground.scene.nodes.length), [route, ground]);
    const scene = useMemo(() => plannedScene(tree, grown, ground, way, drops, now.loose, wants), [tree, grown, ground, way, drops, now, wants]);
    const added = useMemo(() => way.map(index => ground.scene.nodes[index]), [way, ground]);
    const lost = useMemo(() => scene.nodes.filter(node => node.state === 'removed'), [scene]);
    const alone = useMemo(() => distances(now.graph, now.graph.here).points, [now]);
    const reachable = useMemo(() => {
        const near = distances(now.graph, [...now.graph.here, ...way]).points;
        return ground.scene.nodes.flatMap((node, index) => node.state === 'free' && node.kind !== Kind.start && !now.graph.blocked[index] && near[index] < 10000 ? [{ node, points: near[index] }] : []);
    }, [now, way, ground]);
    const loose = [...now.loose].map(index => ground.scene.nodes[index]).filter(node => !added.includes(node));

    const begin = (value: string) => { setChoice(value); setOpened(undefined); setWanted(none); setDropped(none); setSelected(undefined); };
    const open = (plan: TreePlan) => { setOpened(plan); setWanted(plan.wanted); setDropped(plan.dropped); setSelected(undefined); };
    const flip = (list: number[], id: number) => list.includes(id) ? list.filter(one => one !== id) : [...list, id];
    const [refused, setRefused] = useState('');
    const pick = (node: TreeNode | undefined) => {
        setSelected(node);
        setRefused('');
        const index = node && ground.at.get(node.id);
        if (!node || index === undefined || node.kind === Kind.start) return;
        const original = ground.scene.nodes[index];
        if (node.ascendancy) setRefused('Ascendancy passives are not part of a plan. They take other points.');
        else if (original.state !== 'free') setDropped(flip(dropped, node.id));
        else if (!wanted.includes(node.id) && ground.graph.blocked[index]) setRefused(`${node.name} stays locked until another passive is taken, so it cannot be planned from here.`);
        else setWanted(flip(wanted, node.id));
    };
    const want = (id: number) => { setRefused(''); setWanted(flip(wanted, id)); };

    const cost = route?.points ?? 0;
    // Weapon set points are not the same as the others, so a passive dropped from one set pays for nothing here.
    const freed = lost.filter(node => node.weaponSet === 0 && !node.ascendancy).length;
    const short = cost - freed;
    const both = added.filter(node => node.weaponSet > 0).length;
    const status = searching ? 'Looking for the shortest route…'
        : failed ? 'The route could not be worked out. Change the plan to try again.'
            : wanted.length === 0 ? 'Click a passive to want it, or choose one from the list below.'
                : `${points(cost)} for ${passives(wanted.length)} you want. ${route?.exact ? 'This is the shortest there is.' : 'A short route; there may be a shorter one.'}`;
    const unreachable = searching ? [] : (route?.unreachable ?? []).map(index => ground.scene.nodes[index]?.name).filter(Boolean);
    const names = wanted.flatMap(id => { const index = ground.at.get(id); return index === undefined ? [] : [{ node: ground.scene.nodes[index], points: alone[index] }]; });
    const missing = wanted.length - names.length;

    return (
        <>
            <KeptPlans character={character} onOpen={open} />
            <div className='bar'>
                <div className='field'><label htmlFor='plan-start'>Plan from</label>
                    <select id='plan-start' className='plain' value={opened ? 'opened' : choice} onChange={event => begin(event.target.value)}>
                        {opened && <option value='opened'>Kept plan: {opened.name}</option>}
                        {versions.map((one, index) => <option key={String(one.id)} value={String(one.id)}>Version {index + 1}, level {one.level}</option>).reverse()}
                        <optgroup label='An empty tree'>{classes.map(name => <option key={name}>{name}</option>)}</optgroup>
                    </select>
                </div>
                <Button size='small' variant='outline' tone='neutral' label='Clear the plan' disabled={wanted.length + dropped.length === 0} onClick={() => { setWanted(none); setDropped(none); setRefused(''); }} />
            </div>
            <div role='status'>
                <p>{status}</p>
                {!searching && short > 0 && grown.level > 0 && <p>{points(short)} short: that is how many more the plan takes than the {opened ? 'build it began with' : 'version'} had taken at level {grown.level}{freed > 0 && `, after the ${formatWhole(freed)} you get back`}. A code does not say if you have points left to spend.</p>}
                {both > 0 && <p>The route uses {passives(both)} you have for one weapon set only. Each is counted as a point, to take it for both.</p>}
                {unreachable.length > 0 && <p>No way leads to {unreachable.join(', ')} from here.</p>}
                {missing > 0 && <p>{passives(missing)} you wanted {missing === 1 ? 'is' : 'are'} not in the {tree.patch} tree.</p>}
                {refused && <p>{refused}</p>}
            </div>
            {loose.length > 0 && <p>{passives(loose.length)} {loose.length === 1 ? 'hangs' : 'hang'} loose without what you dropped. <Button size='small' variant='outline' label={loose.length === 1 ? 'Drop it too' : 'Drop them too'} onClick={() => setDropped([...dropped, ...loose.map(node => node.id)])} /></p>}
            <ul className='tree-legend plain-list'>
                <li className='kept'>Taken</li><li className='added'>Planned, with a second ring when wanted</li>
                {lost.length > 0 && <li className='removed'>Dropped, with a cross</li>}
                {loose.length > 0 && <li className='loose'>Hangs loose, with a dashed ring</li>}
            </ul>
            <div className='tree-layout'>
                <TreeCanvas ref={canvas} scene={scene} matches={noMatches} selected={selected} onSelect={pick}
                    label='Passive tree to plan on. The arrow keys move it, plus and minus zoom. Choose passives with the keyboard in the lists after it.' />
                <div className='tree-list' role='group' aria-label='Wanted and dropped passives'>
                    <h3>Wanted ({formatWhole(names.length)})</h3>
                    {names.length === 0 && <p className='quiet'>Nothing yet.</p>}
                    <ul className='plain-list'>{names.map(({ node, points: far }) => (
                        <li key={node.id}><button type='button' className='tree-pick added' aria-label={`Stop wanting ${node.name}`} onClick={() => want(node.id)}>
                            {node.name} <small>{far < 10000 ? `${points(far)} on its own` : 'cannot be reached'}</small>{node.stats.map(stat => <span key={stat}>{stat}</span>)}
                        </button></li>))}</ul>
                    {names.length > 0 && <p className='quiet'>Choose one to stop wanting it.</p>}
                    {lost.length > 0 && <><h3>Dropped ({formatWhole(lost.length)})</h3><ul className='plain-list'>{lost.map(node => (
                        <li key={node.id}><button type='button' className='tree-pick removed' aria-label={`Take ${node.name} back`} onClick={() => setDropped(dropped.filter(id => id !== node.id))}>{node.name}</button></li>))}</ul></>}
                    <details><summary>Drop a taken passive</summary><ul className='plain-list'>{scene.nodes.filter(node => node.state === 'kept' && !node.ascendancy && node.kind !== Kind.start).sort((a, b) => b.kind - a.kind || a.name.localeCompare(b.name)).map(node => (
                        <li key={node.id}><button type='button' className='tree-pick' onClick={() => { pick(node); canvas.current?.show(node); }}>{node.name}</button></li>))}</ul></details>
                </div>
            </div>
            <h3>Which is worth its points?</h3>
            <FindPassives reachable={reachable} wanted={wants} onWant={want} onShow={node => { setSelected(node); canvas.current?.show(node); }} />
            {(added.length > 0 || lost.length > 0) && <><h3>What it adds up to</h3><PlanTotals added={added} dropped={lost} /></>}
            <h3>Keep the plan</h3>
            <KeepForm disabled={searching || failed || (added.length === 0 && dropped.length === 0)} plan={{
                character, class: grown.class, ascendancy: grown.ascendancy, level: grown.level, wanted, dropped, taken: grown.passives,
                route: added.map(node => ({ id: node.id, otherId: node.otherId }))
            }} />
            <p className='quiet'>The plan covers the main tree. Ascendancy passives, and points for one weapon set alone, are left as they are. Locked passives are not walked through until what unlocks them is taken.</p>
        </>
    );
};

const noMatches: ReadonlySet<TreeNode> = new Set();
