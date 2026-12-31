import type { Money } from '../Market/units';
import { formatAmount, formatDate } from '../Ui/format';
import { Section } from '../Ui/Page';
import { PacePerMap } from './Bests/Pace/Pace';
import { changeTone, formatChange, formatClock } from './Bests/times';
import type { MapStats } from './mapStats';

const clock = (seconds?: number) => typeof seconds === 'number' ? formatClock(seconds) : '';

/** Each map against the player's own earlier runs of it. */
export const MapTimes = ({ stats, money }: { stats: MapStats[]; money: Money }) => {
    const [pace] = PacePerMap.use();
    const perMap = new Map(stats.map(map => [map.code, map]));
    const rows = pace.data ?? [];
    if (rows.length === 0) return null;
    return (
        <Section title='Map by map' note='The usual time is the middle one, so one long run does not hide it.'>
            <div className='table-scroll'><table className='ledger'>
                <thead><tr><th>Map</th><th className='r'>Runs</th><th className='r'>Fastest</th><th className='r'>Usual</th><th className='r'>Latest</th><th className='r'>Last three</th><th className='r'>Deaths per run</th><th className='r'>Average yield</th></tr></thead>
                <tbody>{rows.map(map => {
                    const other = perMap.get(map.id);
                    return (
                        <tr key={map.id}>
                            <td>{map.areaName}</td>
                            <td className='r'>{map.runs}{map.counted < map.runs && <span className='quiet'> ({map.counted} timed)</span>}</td>
                            <td className='r'>{clock(map.fastestSeconds)}{map.fastestAt && <p className='quiet'>level {map.fastestLevel}, {formatDate(map.fastestAt)}</p>}</td>
                            <td className='r'>{clock(map.medianSeconds)}</td>
                            <td className='r'>{clock(map.latestSeconds)}</td>
                            <td className='r'>{typeof map.trendSeconds === 'number' ? <span className={changeTone(map.trendSeconds)}>{formatChange(map.trendSeconds)}</span> : <span className='quiet'>too few</span>}</td>
                            <td className='r'>{other && other.deaths > 0 ? formatAmount(other.deaths / other.runs) : ''}</td>
                            <td className='r'>{other && other.yields > 0 ? money.format(other.yieldDivine) : ''}</td>
                        </tr>
                    );
                })}</tbody>
            </table></div>
            <p className='quiet' style={{ marginTop: '0.8rem', maxWidth: '75ch' }}>
                Runs with a death, or under a minute inside, are not timed. The log does not say whether a map was finished, so a map you gave up still counts: use Note on its run above to leave the time out. Last three compares them with the runs before, once there are six.
            </p>
        </Section>
    );
};
