import { type ReactNode, useDeferredValue, useEffect, useId, useRef, useState } from 'react';
import { Checkbox, TextInput } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { formatLongDate, plural } from '../../Ui/format';
import { QueryView } from '../../Ui/QueryView';
import { ChangesInPatch, ChangesToLoggedStep, ChangesToVersion, type PassiveChange, type PatchReport, type TreePatch } from './PatchChanges';

export type PatchDrawing = (numbers: ReadonlySet<number>) => ReactNode;

/** Compare by occurrence, so moving a stat or repeating it does not mark an unchanged line. */
const stats = (lines: string[], other: string[], before: boolean) => {
    const left = [...other];
    return lines.map((line, index) => {
        const position = left.indexOf(line);
        if (position >= 0) left.splice(position, 1);
        return <li key={index}>{position >= 0 ? line : before ? <del>{line}</del> : <ins>{line}</ins>}</li>;
    });
};

/** Only its connections changed, so its text is shown once. */
const sameText = (change: PassiveChange) => !change.isNew && !change.isGone && change.nameBefore === change.nameAfter
    && change.kindBefore === change.kindAfter && [...change.statsBefore].sort().join('\n') === [...change.statsAfter].sort().join('\n');

const Side = ({ title, name, kind, lines }: { title: string; name: string; kind: string; lines: ReactNode[] }) => (
    <div>
        {title && <strong>{title}</strong>}
        {name && <div>{name}</div>}
        {kind && <div>{kind}</div>}
        {lines.length > 0 ? <ul className='plain-list'>{lines}</ul> : <p className='quiet'>No stats listed.</p>}
    </div>
);

const Change = ({ change }: { change: PassiveChange }) => {
    const name = change.nameAfter || change.nameBefore;
    return (
        <article className='patch-passive'>
            <h5>{name} <small className='quiet'>#{change.number}</small></h5>
            {change.isGone && <p><strong>Gone from the tree.</strong></p>}
            {change.isNew && <p><strong>New to the tree.</strong></p>}
            {change.connectionsRemoved.length > 0 && <p><strong>Lost {plural(change.connectionsRemoved.length, 'connection')}:</strong> {change.connectionsRemoved.map(link => `${link.name} (#${link.number})`).join(', ')}.</p>}
            {change.connectionsAdded.length > 0 && <p>{plural(change.connectionsAdded.length, 'new connection')}: {change.connectionsAdded.map(link => `${link.name} (#${link.number})`).join(', ')}.</p>}
            {sameText(change)
                ? <ul className='plain-list quiet'>{change.statsAfter.map((line, index) => <li key={index}>{line}</li>)}</ul>
                : <div className='patch-columns'>
                    {!change.isNew && <Side title='Before' name={change.nameBefore !== change.nameAfter && !change.isGone ? change.nameBefore : ''} kind={change.kindBefore !== change.kindAfter && !change.isGone ? change.kindBefore : ''}
                        lines={change.isGone ? change.statsBefore.map((line, index) => <li key={index}>{line}</li>) : stats(change.statsBefore, change.statsAfter, true)} />}
                    {!change.isGone && <Side title={change.isNew ? '' : 'After'} name={change.nameBefore !== change.nameAfter && !change.isNew ? change.nameAfter : ''} kind={change.kindBefore !== change.kindAfter && !change.isNew ? change.kindAfter : ''}
                        lines={change.isNew ? change.statsAfter.map((line, index) => <li key={index}>{line}</li>) : stats(change.statsAfter, change.statsBefore, false)} />}
                </div>}
        </article>
    );
};

const Browse = ({ patch, draw }: { patch: TreePatch; draw: PatchDrawing }) => {
    const id = useId();
    const [search, setSearch] = useState('');
    const [mine, setMine] = useState(false);
    const [drawing, setDrawing] = useState(false);
    const term = useDeferredValue(search.trim());
    const [result] = ChangesInPatch.use({ commit: patch.commit, search: term });
    const only = new Set(patch.mine);
    return (
        <>
            <div className='bar'>
                <div className='field'><label htmlFor={id}>Find by name, stat or number</label><TextInput id={id} className='plain' type='search' value={search} onChange={setSearch} /></div>
                <Checkbox checked={mine} label='Only mine' onChange={setMine} />
            </div>
            <QueryView result={result} empty={<p className='quiet'>No changes available for this export.</p>}>
                {([answer]) => {
                    const changes = mine ? answer.changes.filter(change => only.has(change.number)) : answer.changes;
                    return (
                        <>
                            <details onToggle={event => { if (event.target === event.currentTarget) setDrawing(event.currentTarget.open); }}>
                                <summary>Mark these changes on the tree</summary>
                                {drawing && draw(new Set(changes.filter(change => !change.isGone).map(change => change.number)))}
                            </details>
                            {changes.length === 0 ? <p className='quiet'>No changed passives match. Try another search or turn off Only mine.</p> : changes.map(change => <Change key={change.number} change={change} />)}
                        </>
                    );
                }}
            </QueryView>
        </>
    );
};

const WholePatch = ({ patch, draw }: { patch: TreePatch; draw: PatchDrawing }) => {
    const [open, setOpen] = useState(false);
    return (
        <details onToggle={event => { if (event.target === event.currentTarget) setOpen(event.currentTarget.open); }}>
            <summary>Read all changes in patch {patch.name}</summary>
            {open && <Browse patch={patch} draw={draw} />}
        </details>
    );
};

const Report = ({ report, draw, spotlight, byLog }: { report: PatchReport; draw: PatchDrawing; spotlight?: string; byLog?: boolean }) => {
    const target = useRef<HTMLElement>(null);
    useEffect(() => {
        if (spotlight) target.current?.focus();
    }, [spotlight]);
    return (
        <>
            <h3>What patches changed</h3>
            <p className='quiet'>Published is the date Grinding Gear Games shared the export, not when the patch went live.</p>
            {report.after.map(patch => (
                <section key={patch.commit} className='patch-report' ref={spotlight === patch.commit ? target : undefined} tabIndex={spotlight === patch.commit ? -1 : undefined} aria-label={`Patch ${patch.name}`}>
                    <h4>Patch {patch.name}, published {formatLongDate(patch.published)}</h4>
                    {patch.changes.length === 0 ? <p>None of the passives on this tree changed.</p> : <>
                        <p>{plural(patch.changes.length, 'passive')} on this tree changed.</p>
                        {patch.changes.map(change => <Change key={change.number} change={change} />)}
                    </>}
                    <WholePatch patch={{ ...patch, mine: patch.changes.map(change => change.number) }} draw={draw} />
                </section>
            ))}
            {report.earlier.length > 0 && <details>
                <summary>{report.after.length === 0
                    ? `${byLog ? 'This log step came' : 'Saved'} after patch ${report.earlier[0].name} was published, so the almanac treats these changes as already applied`
                    : 'Read patches already published at the time'}</summary>
                {report.earlier.map(patch => <section key={patch.commit} className='patch-report'>
                    <h4>Patch {patch.name}, published {formatLongDate(patch.published)}</h4>
                    <WholePatch patch={patch} draw={draw} />
                </section>)}
            </details>}
        </>
    );
};

export const VersionPatchChanges = ({ character, version, draw, spotlight }: { character: string; version: Guid; draw: PatchDrawing; spotlight?: string }) => {
    const [result] = ChangesToVersion.use({ character, version });
    return <QueryView result={result} empty={null}>{([report]) => <Report report={report} draw={draw} spotlight={spotlight} />}</QueryView>;
};

export const LoggedPatchChanges = ({ character, step, draw }: { character: string; step: number; draw: PatchDrawing }) => {
    const [result] = ChangesToLoggedStep.use({ character, step });
    return <QueryView result={result} empty={null}>{([report]) => <Report report={report} draw={draw} byLog />}</QueryView>;
};
