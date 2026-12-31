import type { ReactNode } from 'react';
import { formatAmount, formatDuration, formatWhole, plural } from '../Ui/format';
import type { PlayPeriod } from './Comparing/Comparing';

// A rule of thumb, not statistics: under this many maps, one bad map moves every number.
const enoughMaps = 10;

const perHour = (count: number, seconds: number) => seconds > 0 ? formatAmount(count / (seconds / 3600)) : '';

const levels = ({ levelAtStart, levelAtEnd }: PlayPeriod) =>
    levelAtEnd === 0 ? 'not known' : levelAtStart === 0 || levelAtStart === levelAtEnd ? String(levelAtEnd) : `${levelAtStart} to ${levelAtEnd}`;

const rows: [string, (period: PlayPeriod) => ReactNode][] = [
    ['Time played', period => formatDuration(period.playedSeconds)],
    ['Level', levels],
    ['Maps', period => formatWhole(period.maps)],
    ['Maps per hour', period => period.maps > 0 ? perHour(period.maps, period.secondsOutsideCampaign) : ''],
    ['Deaths', period => formatWhole(period.deaths)],
    ['Deaths per hour played', period => perHour(period.deaths, period.playedSeconds)]
];

/** Play on each side of a version, with how much play there is. */
export const PlayAround = ({ before, after, first, latest }: { before: PlayPeriod; after: PlayPeriod; first: boolean; latest: boolean }) => {
    const guessed = before.assumedSeconds + after.assumedSeconds;
    return (
        <div style={{ marginTop: '1rem' }}>
            <h4>What happened around the change</h4>
            <div className='table-scroll'><table className='ledger' style={{ width: 'auto' }}>
                <thead><tr><td /><th scope='col' className='r'>{first ? 'Before it' : 'Version before'}</th><th scope='col' className='r'>{latest ? 'This one, so far' : 'This one'}</th></tr></thead>
                <tbody>{rows.map(([label, value]) => <tr key={label}><th scope='row'>{label}</th><td className='r'>{value(before)}</td><td className='r'>{value(after)}</td></tr>)}</tbody>
            </table></div>
            {(before.maps < enoughMaps || after.maps < enoughMaps) && (
                <p><strong>Too few maps to compare.</strong> There are {plural(before.maps, 'map')} before and {plural(after.maps, 'map')} after, and with fewer than {enoughMaps} on a side one bad map moves everything.</p>
            )}
            <p className='quiet'>This does not show that the build is the reason. Levels, areas and luck change too.{guessed > 0 && ` For ${formatDuration(guessed)} of this play the log did not name the character, so the almanac assumed it.`}</p>
        </div>
    );
};
