import { useId, useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Link } from 'react-router-dom';
import { formatDateTime, formatWhole } from '../../../Ui/format';
import { Section } from '../../../Ui/Page';
import type { LogCheck, LogFinding } from './LogCheck';
import { LogFindingKind } from './LogFindingKind';
import { LogLineKind } from './LogLineKind';

const lineNames: Record<LogLineKind, string> = {
    [LogLineKind.opening]: 'Session start',
    [LogLineKind.area]: 'Area entry',
    [LogLineKind.areaName]: 'Area name',
    [LogLineKind.level]: 'Level reached',
    [LogLineKind.death]: 'Death',
    [LogLineKind.reward]: 'Reward',
    [LogLineKind.passivePicked]: 'Passive picked',
    [LogLineKind.passiveTakenBack]: 'Passive taken back'
};

const findingText = ({ kind, line, sessions }: LogFinding) => {
    switch (kind) {
        case LogFindingKind.noAreas:
            return 'The game opened several times but no area lines were read. If you played, the area line format may have changed.';
        case LogFindingKind.noLevels:
            return 'Many campaign area entries were read but no level lines. If you levelled up in this log, the wording may have changed.';
        case LogFindingKind.possibleNonEnglish:
            return 'The game may not be using English. Sessions, areas, maps and times still work. If you levelled up here, the wording may not be supported.';
        case LogFindingKind.nonEnglishLevels:
            return 'Level lines were read in a language other than English. You can teach the almanac a death line below.';
        case LogFindingKind.nearMisses:
            return 'Some game lines look familiar but do not match. Their format may have changed.';
        case LogFindingKind.missingRecently:
            return `Lines for ${lineNames[line ?? LogLineKind.area].toLowerCase()} were common before but not seen in the last ${sessions} finished sessions. Their format may have changed.`;
    }
};

const findingsOf = (check: LogCheck) => {
    if (check.findings.length > 0) return check.findings.map(findingText);
    return check.counts.some(row => row.kind === LogLineKind.area && row.count > 0)
        ? ['The lines seen so far read fine.']
        : ['Not enough play to check yet. Enter an area and check again.'];
};

const Report = ({ check, title }: { check: LogCheck; title: string }) => {
    const id = useId();
    const [copyState, setCopyState] = useState<'copied' | 'failed'>();
    const report = [
        `Exile Almanac log check: ${title}`,
        ...check.counts.map(row => `${lineNames[row.kind]}: ${row.count}${row.lastAt ? ` (last: ${new Date(row.lastAt).toISOString()})` : ''}`),
        '', ...findingsOf(check),
        ...(check.examples.length > 0 ? ['', 'Redacted examples:', ...check.examples] : [])
    ].join('\n');
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(report);
            setCopyState('copied');
        } catch {
            setCopyState('failed');
        }
    };
    return (
        <>
            <Button size='small' variant='outline' label='Copy a report' aria-label={`Copy a report for the ${title.toLowerCase()}`} onClick={() => void copy()} />
            {copyState === 'failed' && <div className='field' style={{ marginTop: '0.75rem' }}>
                <label htmlFor={id}>Text for a bug report</label>
                <textarea id={id} className='plain' readOnly rows={6} value={report} />
            </div>}
            <p className='quiet' role='status'>{copyState === 'copied' ? 'Copied. Nothing was sent anywhere.' : copyState === 'failed' ? 'Copying did not work here. Select the report text and copy it.' : ''}</p>
        </>
    );
};

const FileCheck = ({ check, title }: { check: LogCheck; title: string }) => (
    <div style={{ marginBottom: '1.25rem' }}>
        <h3>{title}</h3>
        <table className='ledger' aria-label={title}>
            <thead><tr><th scope='col'>Line</th><th scope='col'>Read</th><th scope='col'>Last seen</th></tr></thead>
            <tbody>{check.counts.map(row => (
                <tr key={row.kind}>
                    <th scope='row'>{lineNames[row.kind]}</th>
                    <td>{formatWhole(row.count)}</td>
                    <td>{row.lastAt ? formatDateTime(row.lastAt) : 'Never'}</td>
                </tr>
            ))}</tbody>
        </table>
        <div style={{ margin: '0.75rem 0' }}>{findingsOf(check).map(finding => <p key={finding}>{finding}</p>)}</div>
        {check.examples.length > 0 && <>
            <p>Examples with names and other details left out:</p>
            <ul>{check.examples.map(example => <li key={example}><code style={{ overflowWrap: 'anywhere' }}>{example}</code></li>)}</ul>
        </>}
        <Report check={check} title={title} />
    </div>
);

export const LogCheckSection = ({ followed, imported, loading, failed }: { followed?: LogCheck; imported?: LogCheck; loading: boolean; failed: boolean }) => (
    <Section title='Is my log being read right?' note={<>Every line the almanac knows is counted, also for characters you did not pick. Since patch 1.0 the game only logs passive points. Tick the rest on <Link to='/rewards'>Permanent rewards</Link>.</>}>
        {failed && <p role='alert'>The log check could not be loaded. Try reloading this page.</p>}
        {loading && !followed && !imported && <p className='quiet' role='status'>Loading the log check…</p>}
        {!failed && !loading && !followed && !imported && <p className='quiet'>Follow your Client.txt or upload a copy above to check it.</p>}
        {followed && <FileCheck check={followed} title='Followed file' />}
        {imported && <FileCheck check={imported} title='Last uploaded file' />}
    </Section>
);
