import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { formatDateTime, formatWhole } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { type GrownTree, TreesOfCharacter } from './Growing';
import { buildScene, Kind, kindNames, loadTree, type NodeState, type Scene, search, type TreeData, type TreeNode } from './tree';
import { VersionPatchChanges } from '../PatchChanges/PatchChangesPanel';
import { PatchTree } from '../PatchChanges/PatchTree';
import { Planner } from '../TreePlans/Planner';
import { describeNode, TreeCanvas, type TreeHandle } from './TreeCanvas';

const passives = (count: number) => `${formatWhole(count)} ${count === 1 ? 'passive' : 'passives'}`;

/** What the drawing leaves out or cannot vouch for. */
const Doubts = ({ scene, version, before, tree }: { scene: Scene; version: GrownTree; before?: GrownTree; tree: TreeData }) => {
    const others = [...new Set([version, before].map(one => one?.treeVersion).filter((made): made is string => !!made && !made.startsWith('1_0')))];
    const doubts = [
        scene.unknown > 0 && `${passives(scene.unknown)} in this version ${scene.unknown === 1 ? 'is' : 'are'} not in the ${tree.patch} tree, so not drawn or counted. Another patch may have had ${scene.unknown === 1 ? 'it' : 'them'}.`,
        scene.unknownBefore > 0 && `${passives(scene.unknownBefore)} in the version it is compared with ${scene.unknownBefore === 1 ? 'is' : 'are'} not in the ${tree.patch} tree either.`,
        scene.elsewhere > 0 && `${passives(scene.elsewhere)} of another ascendancy ${scene.elsewhere === 1 ? 'is' : 'are'} not drawn or counted.`,
        others.length > 0 && `Path of Building made ${others.length > 1 || before ? 'these codes' : 'this code'} with tree ${others.join(' and ').replaceAll('_', '.')}, and the drawing is patch ${tree.patch}. A passive can have had another place, name or stats then.`
    ].filter((doubt): doubt is string => !!doubt);
    return <>{doubts.map(doubt => <p key={doubt} className='quiet'>{doubt}</p>)}</>;
};

const Taken = ({ scene, state, title, selected, onChoose }: { scene: Scene; state: NodeState; title: string; selected?: number; onChoose: (node: TreeNode) => void }) => {
    const nodes = scene.nodes.filter(node => node.state === state && (node.kind === Kind.keystone || node.kind === Kind.notable))
        .sort((a, b) => b.kind - a.kind || Number(b.ascendancy) - Number(a.ascendancy) || a.name.localeCompare(b.name));
    if (nodes.length === 0) return null;
    return (
        <>
            <h3>{title} ({formatWhole(nodes.length)})</h3>
            <ul className='plain-list'>
                {nodes.map(node => (
                    <li key={node.id}>
                        <button type='button' className={`tree-pick ${state}`} aria-pressed={node.id === selected} onClick={() => onChoose(node)}>
                            {node.name}{(node.kind === Kind.keystone || node.ascendancy) && <small> {node.ascendancy ? 'ascendancy' : kindNames[node.kind].toLowerCase()}</small>}
                        </button>
                    </li>
                ))}
            </ul>
        </>
    );
};

const Grown = ({ character, versions, tree, onPlan }: { character: string; versions: GrownTree[]; tree: TreeData; onPlan: (version: GrownTree) => void }) => {
    const [request, setRequest] = useSearchParams();
    const [chosenId, setChosenId] = useState(request.get('version') ?? '');
    const spotlight = request.get('patch') ?? undefined;
    const [comparedId, setComparedId] = useState('previous');
    const [selected, setSelected] = useState<TreeNode>();
    const [text, setText] = useState('');
    const canvas = useRef<TreeHandle>(null);
    const found = versions.findIndex(version => String(version.id) === (request.get('version') ?? chosenId));
    const index = found < 0 ? versions.length - 1 : found;
    const version = versions[index];
    const before = comparedId === 'previous' ? versions[index - 1] : versions.find(candidate => String(candidate.id) === comparedId && candidate !== version);
    const scene = useMemo(() => buildScene(tree, version, before), [tree, version, before]);
    const matches = useMemo(() => search(scene.nodes, text), [scene, text]);
    const matching = useMemo(() => new Set(matches), [matches]);
    const label = (one: GrownTree) => `Version ${versions.indexOf(one) + 1}, ${formatDateTime(one.usedFrom)}, level ${one.level}`;
    const inside = (one: GrownTree) => label(one).replace('Version', 'version');
    const { kept, added, removed } = scene.counts;
    const numbers = before
        ? `${formatWhole(kept)} kept, ${formatWhole(added)} added and ${formatWhole(removed)} removed since version ${versions.indexOf(before) + 1}`
        : `${passives(kept)} taken`;
    const show = useCallback((node: TreeNode) => { setSelected(node); canvas.current?.show(node); }, []);
    const told = selected && scene.nodes.find(node => node.id === selected.id);
    const place = matches.findIndex(node => node.id === selected?.id);
    const go = (way: number) => show(matches[place < 0 ? way > 0 ? 0 : matches.length - 1 : (place + way + matches.length) % matches.length]);
    const takenMatches = matches.filter(node => node.state === 'kept' || node.state === 'added').length;

    return (
        <>
            <div className='bar'>
                {versions.length > 1 && (
                    <div className='field tree-slider'>
                        <label htmlFor='tree-version'>{label(version)}</label>
                        <input id='tree-version' type='range' min={1} max={versions.length} step={1} value={index + 1} aria-valuetext={label(version)}
                            onChange={event => {
                                setChosenId(String(versions[Number(event.target.value) - 1].id));
                                if (request.has('version') || request.has('patch')) {
                                    const next = new URLSearchParams(request);
                                    next.delete('version'); next.delete('patch');
                                    setRequest(next, { replace: true });
                                }
                            }} />
                    </div>
                )}
                {versions.length > 1 && (
                    <div className='field'>
                        <label htmlFor='tree-compared'>Compared with</label>
                        <select id='tree-compared' className='plain' value={comparedId} onChange={event => setComparedId(event.target.value)}>
                            <option value='previous'>The version before it</option>
                            <option value='none'>Nothing</option>
                            {versions.map(one => <option key={String(one.id)} value={String(one.id)}>{label(one)}</option>)}
                        </select>
                    </div>
                )}
                <div className='field'>
                    <label htmlFor='tree-search'>Find by name or stat</label>
                    <input id='tree-search' className='plain' type='search' placeholder='cold resistance' value={text} onChange={event => setText(event.target.value)}
                        onKeyDown={event => { if (event.key === 'Enter' && matches.length > 0) { event.preventDefault(); go(event.shiftKey ? -1 : 1); } }} />
                </div>
                {matches.length > 0 && <Button size='small' variant='outline' tone='neutral' label='Next match' onClick={() => go(1)} />}
                <Button size='small' label='Plan from this version' onClick={() => onPlan(version)} />
            </div>
            <p role='status'>
                {versions.length === 1 && `${label(version)}. `}{numbers}{scene.moved > 0 && `, ${formatWhole(scene.moved)} now for another weapon set`}.
                {text.trim().length > 1 && ` ${matches.length === 0 ? 'Nothing in the tree matches' : `${formatWhole(matches.length)} ${matches.length === 1 ? 'match' : 'matches'}, ${formatWhole(takenMatches)} of them taken`}.`}
            </p>
            {before && <p className='quiet'>{comparedId === 'previous' ? 'Move the slider to see the tree grow.' : `Compared with ${inside(before)}.`}</p>}
            <ul className='tree-legend plain-list'>
                <li className='kept'>{before ? 'Notables kept' : 'Taken'}</li>
                {before && <><li className='added'>Added, with a ring</li><li className='removed'>Removed, with a cross</li></>}
                {matches.length > 0 && <li className='match'>Matches the search</li>}
            </ul>
            <div className='tree-layout'>
                <TreeCanvas ref={canvas} scene={scene} matches={matching} selected={selected} onSelect={setSelected}
                    label={`Passive tree of ${inside(version)}: ${numbers}. The arrow keys move it, plus and minus zoom. The notables and keystones are listed after it.`} />
                <div className='tree-list' role='group' aria-label='Notables and keystones'>
                    <Taken scene={scene} state='added' title='Notables added' selected={selected?.id} onChoose={show} />
                    <Taken scene={scene} state='removed' title='Notables removed' selected={selected?.id} onChoose={show} />
                    <Taken scene={scene} state='kept' title={before ? 'Notables kept' : 'Notables and keystones'} selected={selected?.id} onChoose={show} />
                </div>
            </div>
            <p role='status' className={told ? undefined : 'sr-only'}>{told && <><strong>{told.name}</strong> ({describeNode(told).toLowerCase()}){told.stats.length > 0 && `: ${told.stats.join(', ')}`}</>}</p>
            <VersionPatchChanges key={String(version.id)} character={character} version={version.id} spotlight={spotlight}
                draw={numbers => <PatchTree scene={scene} numbers={numbers} />} />
            <Doubts scene={scene} version={version} before={before} tree={tree} />
            <p className='quiet'>Tree data: Grinding Gear Games’ own <a href='https://github.com/grindinggear/poe2-skilltree-export' target='_blank' rel='noreferrer'>passive tree export</a>, patch {tree.patch}. The drawing is the almanac’s own, with the ascendancy in the middle.</p>
        </>
    );
};

const OpenTree = ({ character }: { character: string }) => {
    const [versions] = TreesOfCharacter.use({ character });
    const [tree, setTree] = useState<TreeData>();
    const [failed, setFailed] = useState(false);
    const [attempt, setAttempt] = useState(0);
    const [plan, setPlan] = useState<{ from?: GrownTree }>();
    useEffect(() => {
        let gone = false;
        loadTree().then(data => { if (!gone) setTree(data); }, () => { if (!gone) setFailed(true); });
        return () => { gone = true; };
    }, [attempt]);
    if (failed) {
        return <Notice title='The passive tree could not be loaded' failed actions={<Button size='small' variant='outline' label='Try again' onClick={() => { setFailed(false); setAttempt(attempt + 1); }} />}>Check that the almanac is running, then try again.</Notice>;
    }
    if (!tree) return <p className='quiet' role='status'>Loading the tree…</p>;
    if (plan) {
        return (
            <>
                <p style={{ marginBottom: '1.25rem' }}><Button size='small' variant='outline' tone='neutral' label={versions.data?.length ? 'Back to the saved versions' : 'Back to builds'} onClick={() => setPlan(undefined)} /></p>
                <Planner character={character} tree={tree} versions={versions.data} from={plan.from} />
            </>
        );
    }
    return (
        <QueryView result={versions} empty={<><p className='quiet'>Save a version above to see its tree, or plan one from an empty tree.</p><Button size='small' label='Plan on an empty tree' onClick={() => setPlan({})} /></>}>
            {all => <Grown character={character} versions={all} tree={tree} onPlan={from => setPlan({ from })} />}
        </QueryView>
    );
};

/** The passive tree of a character's build, loaded when it is first opened. */
export const TreeSection = ({ character }: { character: string }) => {
    const [request] = useSearchParams();
    const patch = request.get('patch');
    const [open, setOpen] = useState(!!patch);
    useEffect(() => { if (patch) setOpen(true); }, [patch]);
    return (
        <Section title='Passive tree' note='What each version took, and a plan for what to take next.'>
            <details open={open} onToggle={event => { if (event.target === event.currentTarget) setOpen(event.currentTarget.open); }}>
                <summary>Draw the tree or plan on it</summary>
                {open && <div style={{ marginTop: '0.8rem' }}><OpenTree character={character} /></div>}
            </details>
        </Section>
    );
};
