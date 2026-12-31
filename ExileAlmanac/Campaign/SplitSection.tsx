import { useState } from 'react';
import { changeTone, formatChange, formatClock, standingNote } from '../Atlas/Bests/times';
import { TimeToggle } from '../Atlas/Bests/TimeToggle';
import { formatDuration, plural } from '../Ui/format';
import { Figure, Figures, Section } from '../Ui/Page';
import { type CampaignSplits, SplitsPerCharacter } from './Splits/Splits';

const Change = ({ seconds }: { seconds?: number }) => typeof seconds === 'number' ? <span className={changeTone(seconds)}>{formatChange(seconds)}</span> : null;
const clock = (seconds?: number) => typeof seconds === 'number' ? formatClock(seconds) : '';

const compared = ({ earlierCharacters, bestCharacter, bestComplete }: CampaignSplits) =>
    earlierCharacters === 0 ? 'This is your first character in the log, so there is nothing earlier to compare with.'
        : `Compared with ${bestCharacter}, ${bestComplete ? 'your fastest earlier character to reach maps' : 'the earlier character that got furthest'}${earlierCharacters > 1 ? `, and the middle time of your ${earlierCharacters} earlier characters` : ''}.`;

/** One character against the player's own earlier ones: act by act, area by area, and the sum of the best parts. */
export const SplitSection = () => {
    const [splits] = SplitsPerCharacter.use();
    const [chosen, setChosen] = useState('');
    const all = splits.data ?? [];
    if (all.length === 0) return null;
    const run = all.find(candidate => candidate.id === chosen) ?? all[0];
    const earlier = run.earlierCharacters > 0;
    const several = run.earlierCharacters > 1;
    const timed = run.areas.filter(area => typeof area.runningSeconds === 'number');
    const running = timed.length > 0 ? timed[timed.length - 1].runningSeconds : undefined;
    return (
        <Section title='Splits' note={compared(run)}>
            <div className='bar'><div className='field'><label htmlFor='campaign-character'>Character</label><select id='campaign-character' className='plain' value={run.id} onChange={event => setChosen(event.target.value)}>{all.map(other => <option key={other.id}>{other.id}</option>)}</select></div></div>
            <Figures>
                {typeof running === 'number' && <Figure label={`Against ${run.bestCharacter}, ${plural(timed.length, 'area')}`} value={formatChange(running)} tone={running > 0 ? 'bad' : running < 0 ? 'good' : undefined} />}
                {run.parts > 0 && <Figure label={`${run.id} in ${plural(run.parts, 'area')}`} value={formatClock(run.partsSeconds)} />}
                {run.parts > 0 && <Figure label='Sum of your best parts there' value={formatClock(run.fastestPartsSeconds)} />}
            </Figures>
            <div className='table-scroll' style={{ marginTop: '1.5rem' }}><table className='ledger'>
                <thead><tr><th>Act, town included</th><th className='r'>Time</th>{earlier && <th className='r'>{run.bestCharacter}</th>}{earlier && <th className='r'>Difference</th>}{several && <th className='r'>Middle of earlier</th>}</tr></thead>
                <tbody>{run.acts.map(act => (
                    <tr key={act.act}>
                        <td>Act {act.act}{!act.complete && <span className='quiet'> not all seen</span>}</td>
                        <td className='r'>{formatDuration(act.seconds)}</td>
                        {earlier && <td className='r'>{typeof act.bestSeconds === 'number' ? formatDuration(act.bestSeconds) : ''}</td>}
                        {earlier && <td className='r'>{act.complete && typeof act.bestSeconds === 'number' && <Change seconds={act.seconds - act.bestSeconds} />}</td>}
                        {several && <td className='r'>{typeof act.medianSeconds === 'number' ? formatDuration(act.medianSeconds) : ''}</td>}
                    </tr>
                ))}</tbody>
            </table></div>
            <div className='table-scroll' style={{ marginTop: '1.5rem' }}><table className='ledger'>
                <thead><tr><th>Area</th><th className='r'>Act</th><th className='r'>Time</th>{earlier && <th className='r'>{run.bestCharacter}</th>}{earlier && <th className='r'>Difference</th>}{earlier && <th className='r'>So far</th>}{several && <th className='r'>Middle of earlier</th>}<th className='r'>Best part</th><th className='r'>Entries</th><th className='r'>Deaths</th><th><span className='sr-only'>Whether the time counts</span></th></tr></thead>
                <tbody>{run.areas.map(area => (
                    <tr key={area.id}>
                        <td>{area.name}{standingNote[area.standing] && <p className='quiet'>{standingNote[area.standing]}</p>}</td>
                        <td className='r'>{area.act}</td>
                        <td className='r'>{formatClock(area.seconds)}</td>
                        {earlier && <td className='r'>{clock(area.bestSeconds)}</td>}
                        {earlier && <td className='r'><Change seconds={area.changeSeconds} /></td>}
                        {earlier && <td className='r'><Change seconds={area.runningSeconds} /></td>}
                        {several && <td className='r'>{clock(area.medianSeconds)}</td>}
                        <td className='r'>{clock(area.fastestSeconds)}</td>
                        <td className='r'>{area.visits}</td>
                        <td className='r bad'>{area.deaths || ''}</td>
                        <td className='r'><TimeToggle id={area.id} name={area.name} standing={area.standing} /></td>
                    </tr>
                ))}</tbody>
            </table></div>
            <p className='quiet' style={{ marginTop: '0.8rem', maxWidth: '75ch' }}>
                An area’s time is every visit up to the first map added together. An area with a death is compared at its full time but is never a best part, and one left within a minute is not compared. The log does not say whether you finished an area, so leave a time out when you skipped most of it.
            </p>
        </Section>
    );
};
