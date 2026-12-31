import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { formatDateTime, formatDuration, plural } from '../../Ui/format';
import type { PlayRecord } from './Comparing/Comparing';
import { PlayMeasure } from './PlayMeasure';

const shownAtFirst = 8;

const heads: Record<PlayMeasure, string[]> = {
    [PlayMeasure.unknown]: [],
    [PlayMeasure.deathsPerHour]: ['Session', 'Played', 'In town or hideout', 'Deaths'],
    [PlayMeasure.townShare]: ['Session', 'Played', 'In town or hideout', 'Share'],
    [PlayMeasure.mapTime]: ['Map run', 'Map', 'Time', 'Usual time'],
    [PlayMeasure.lateDeaths]: ['Death', 'Area', 'Part of the session']
};

const cells = (measure: PlayMeasure, record: PlayRecord): string[] => {
    switch (measure) {
        case PlayMeasure.deathsPerHour: return [formatDuration(record.seconds), formatDuration(record.townSeconds), String(record.deaths)];
        case PlayMeasure.townShare: return [formatDuration(record.seconds), formatDuration(record.townSeconds), `${Math.round(100 * record.townSeconds / Math.max(1, record.seconds))}%`];
        case PlayMeasure.mapTime: return [record.areaName, formatDuration(record.seconds), formatDuration(record.usualSeconds)];
        case PlayMeasure.lateDeaths: return [record.areaName, record.late ? 'last third' : 'earlier'];
        default: return [];
    }
};

const pages: Partial<Record<PlayMeasure, { path: string; label: string }>> = {
    [PlayMeasure.deathsPerHour]: { path: '/deaths', label: 'All deaths' },
    [PlayMeasure.lateDeaths]: { path: '/deaths', label: 'All deaths' },
    [PlayMeasure.mapTime]: { path: '/maps', label: 'All map runs' },
    [PlayMeasure.townShare]: { path: '/sessions', label: 'All sessions' }
};

/** What is behind the number that stands out; each row leads to its session. */
export const RecordList = ({ measure, records }: { measure: PlayMeasure; records: PlayRecord[] }) => {
    const [all, setAll] = useState(false);
    const shown = all ? records : records.slice(0, shownAtFirst);
    const page = pages[measure];
    return (
        <>
            <h3 style={{ fontSize: '1.2rem', marginTop: '1.25rem' }}>What is behind it</h3>
            <div className='table-scroll'><table className='ledger'>
                <thead><tr>{heads[measure].map(head => <th key={head}>{head}</th>)}</tr></thead>
                <tbody>{shown.map((record, index) => (
                    <tr key={index}>
                        <td><Link to={`/sessions/${String(record.sessionId)}`}>{formatDateTime(record.at)}</Link></td>
                        {cells(measure, record).map((cell, column) => <td key={column}>{cell}</td>)}
                    </tr>
                ))}</tbody>
            </table></div>
            <div className='bar' style={{ marginTop: '0.6rem', alignItems: 'center' }}>
                {records.length > shownAtFirst && <Button text label={all ? 'Show fewer' : `Show all ${plural(records.length, 'row')}`} aria-expanded={all} onClick={() => setAll(!all)} />}
                {page && <Link to={page.path}>{page.label}</Link>}
            </div>
        </>
    );
};
