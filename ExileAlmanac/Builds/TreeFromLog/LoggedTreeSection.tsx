import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { formatDateTime, formatWhole } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { buildScene, loadTree, type TreeData, type TreeNode } from '../Growing/tree';
import { describeNode, TreeCanvas } from '../Growing/TreeCanvas';
import { LoggedPatchChanges } from '../PatchChanges/PatchChangesPanel';
import { PatchTree } from '../PatchChanges/PatchTree';
import { PassiveNames } from '../PassiveNames';
import { DoubtKind } from './DoubtKind';
import { type LoggedTree, type LoggedTreeStep, TreeByLog } from './TreeFromLog';

const nowhere = '00000000-0000-0000-0000-000000000000';
const counted = (count: number, one: string, many: string) => `${formatWhole(count)} ${count === 1 ? one : many}`;
const levelText = (level: number) => level > 0 ? `level ${level}` : 'level not known';
const isVersion = (step: LoggedTreeStep) => String(step.versionId) !== nowhere;
const stepText = (step: LoggedTreeStep) => `${isVersion(step) ? 'Saved version, ' : ''}${levelText(step.level)}, ${formatDateTime(step.at)}`;

const Drawing = ({ logged, step, before, marks }: { logged: LoggedTree; step: LoggedTreeStep; before?: LoggedTreeStep; marks?: ReadonlySet<number> }) => {
    const [tree, setTree] = useState<TreeData>();
    const [failed, setFailed] = useState(false);
    const [selected, setSelected] = useState<TreeNode>();
    useEffect(() => {
        let gone = false;
        loadTree().then(data => { if (!gone) setTree(data); }, () => { if (!gone) setFailed(true); });
        return () => { gone = true; };
    }, []);
    const scene = useMemo(() => {
        if (!tree) return undefined;
        const start = tree.classes[logged.class]?.start;
        const drawn = (one: LoggedTreeStep) => ({
            id: one.versionId, usedFrom: one.at, level: one.level, class: logged.class, ascendancy: logged.ascendancy, treeVersion: '1_0',
            passives: start ? [{ id: start, weaponSet: 0 }, ...one.passives] : one.passives
        });
        return buildScene(tree, drawn(step), before && drawn(before));
    }, [tree, logged, step, before]);
    const matches = useMemo(() => new Set<TreeNode>(), []);
    if (failed) return <Notice title='The passive tree could not be loaded' failed>Check that the almanac is running, then open this page again.</Notice>;
    if (!scene) return <p className='quiet'>Loading the tree.</p>;
    if (marks) return <PatchTree scene={scene} numbers={marks} />;
    const told = selected && scene.nodes.find(node => node.id === selected.id);
    return (
        <>
            <TreeCanvas scene={scene} matches={matches} selected={selected} onSelect={setSelected}
                label={`Passive tree by the game log at ${stepText(step)}: ${counted(step.passives.length, 'passive', 'passives')}. The arrow keys move it, plus and minus zoom. What was picked at each level is listed after it.`} />
            <p role='status' className='quiet'>{told ? describeNode(told) : 'Choose a passive on the tree to read what it does.'}</p>
        </>
    );
};

const doubtText: Record<DoubtKind, (count: number) => string> = {
    [DoubtKind.pickedAgain]: count => `${counted(count, 'passive was', 'passives were')} picked again without being taken back. The earlier pick was most likely cancelled, or it was picked for the other weapon set.`,
    [DoubtKind.neverPicked]: count => `${counted(count, 'passive was', 'passives were')} taken back without being picked before. Older lines may be missing from the log.`,
    [DoubtKind.notJoined]: count => `${counted(count, 'pick does', 'picks do')} not connect to the rest, so ${count === 1 ? 'it is' : 'they are'} left out of the tree. That can be a cancelled plan, or a passive that a keystone or jewel lets you take from afar.`,
    [DoubtKind.notInVersion]: count => `${counted(count, 'pick was', 'picks were')} not in the version you saved next, so ${count === 1 ? 'it is' : 'they are'} left out from there on.`
};

const Doubts = ({ logged }: { logged: LoggedTree }) => {
    const groups = [DoubtKind.pickedAgain, DoubtKind.neverPicked, DoubtKind.notJoined, DoubtKind.notInVersion]
        .map(kind => ({ kind, clicks: logged.doubts.filter(doubt => doubt.kind === kind).map(doubt => doubt.click) })).filter(group => group.clicks.length > 0);
    return (
        <>
            {groups.map(({ kind, clicks }) => (
                <details key={kind}>
                    <summary>{doubtText[kind](clicks.length)}</summary>
                    <ul className='plain-list'>{clicks.map((click, index) => <li key={index}>{click.name}, {levelText(click.level)}, <Link to={`/sessions/${String(click.sessionId)}`}>{formatDateTime(click.at)}</Link></li>)}</ul>
                </details>
            ))}
            {logged.offTree > 0 && <p className='quiet'>{counted(logged.offTree, 'click was', 'clicks were')} on passives this tree does not have, so left out. They can be from the atlas or from another patch.</p>}
            {logged.assumedCharacter > 0 && <p className='quiet'>{counted(logged.assumedCharacter, 'click is', 'clicks are')} from sessions that never name a character. The almanac assumes you went on with the one played before.</p>}
            {!logged.class && <p className='quiet'>The log has not named the class yet, so the almanac cannot check which passives connect.</p>}
        </>
    );
};

const Order = ({ logged }: { logged: LoggedTree }) => {
    const [message, setMessage] = useState('');
    const lines = logged.order.map(click => `${levelText(click.level)}: ${click.name}`);
    const copy = async () => {
        try { await navigator.clipboard.writeText(lines.join('\n')); setMessage('Copied.'); }
        catch { setMessage('The browser did not allow copying. Select the list and copy it yourself.'); }
    };
    const untold = (logged.steps.at(-1)?.passives.length ?? 0) - lines.length;
    return (
        <details>
            <summary>The order you picked them in</summary>
            {untold > 0 && <p className='quiet'>{counted(untold, 'passive is', 'passives are')} known only from a saved version, so the order is not known and {untold === 1 ? 'it is' : 'they are'} not in the list.</p>}
            <p><Button size='small' variant='outline' label='Copy the list' onClick={() => void copy()} /> <span role='status'>{message}</span></p>
            <ol className='plain-list'>{lines.map((line, index) => <li key={index}>{line}</li>)}</ol>
        </details>
    );
};

const Logged = ({ logged }: { logged: LoggedTree }) => {
    // Until the slider is moved it stays at the latest step, also when a new one comes in.
    const [chosen, setChosen] = useState<number>();
    const [drawn, setDrawn] = useState(false);
    const last = logged.steps.length - 1;
    const index = Math.min(chosen ?? last, last);
    const step = logged.steps[index];
    const differs = logged.pickedSince.length + logged.goneSince.length > 0;
    return (
        <>
            <p>This comes from clicks in the game log, which does not say whether you confirmed them. It does not say the weapon set or the attribute you chose either.</p>
            <p><strong>{counted(logged.steps[last].passives.length, 'passive', 'passives')}</strong> now, from {counted(logged.clicks, 'click', 'clicks')}. {logged.doubts.length === 0 ? 'Every click fits.' : `${counted(logged.doubts.length, 'click does', 'clicks do')} not fit.`}</p>
            <Doubts logged={logged} />
            {String(logged.versionId) !== nowhere && (
                <div style={{ overflowWrap: 'anywhere' }}>
                    <h3>Against your latest saved version</h3>
                    {!differs && <p className='quiet'>The same passives.</p>}
                    {logged.pickedSince.length > 0 && <p>Picked since: <PassiveNames ids={logged.pickedSince} /></p>}
                    {logged.goneSince.length > 0 && <p>Taken back since: <PassiveNames ids={logged.goneSince} /></p>}
                    {differs && <p className='quiet'>Save a new version to make it certain.</p>}
                </div>
            )}
            <div className='bar'>
                <div className='field tree-slider'>
                    <label htmlFor='logged-step'>{stepText(step)}</label>
                    <input id='logged-step' type='range' min={1} max={last + 1} step={1} value={index + 1} aria-valuetext={stepText(step)}
                        onChange={event => { const at = Number(event.target.value) - 1; setChosen(at === last ? undefined : at); }} />
                </div>
            </div>
            <div style={{ overflowWrap: 'anywhere' }}>
                {isVersion(step) && <p>A version you saved. The tree goes on from what it has.</p>}
                {step.picked.length > 0 && <p>Picked: {step.picked.map(click => click.name).join(', ')}</p>}
                {step.takenBack.length > 0 && <p>Taken back: {step.takenBack.map(click => click.name).join(', ')}</p>}
                {!isVersion(step) && <p><Link to={`/sessions/${String(step.sessionId)}`}>Open the session</Link></p>}
            </div>
            <details onToggle={event => { if (event.target === event.currentTarget) setDrawn(event.currentTarget.open); }}>
                <summary>Draw this tree</summary>
                {drawn && <Drawing logged={logged} step={step} before={logged.steps[index - 1]} />}
            </details>
            <LoggedPatchChanges key={index} character={logged.character} step={index} draw={numbers => <Drawing logged={logged} step={step} marks={numbers} />} />
            <Order logged={logged} />
        </>
    );
};

/** The passive tree of a character as the clicks in the game log tell it. */
export const LoggedTreeSection = ({ character }: { character: string }) => {
    const [trees] = TreeByLog.use({ character });
    return (
        <Section title='Passive tree by the game log' note='Followed from your clicks, without a code.'>
            <QueryView result={trees} empty={<p className='quiet'>The log has no clicks on the passive tree for {character} yet. Pick a passive in the game, and it shows here. <Link to='/log'>Check the game log</Link></p>}>
                {all => <Logged logged={all[0]} />}
            </QueryView>
        </Section>
    );
};
