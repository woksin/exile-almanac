import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDateTime, formatWhole } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { CountDrops } from './Counting/Counting';
import { LeaveOutDrops } from './LeavingOut/LeavingOut';
import { DropRunStanding } from './Maps/DropRunStanding';
import type { DropRun } from './Maps/Maps';

const step = 15;
const standings: Record<DropRunStanding, string> = {
    [DropRunStanding.notLogged]: 'No, not logged from beginning to end',
    [DropRunStanding.underway]: 'Not yet, you may still be in it',
    [DropRunStanding.leftOut]: 'No, you left it out',
    [DropRunStanding.counts]: 'Yes'
};

const MapRow = ({ run }: { run: DropRun }) => {
    const [message, setMessage] = useState('');
    const [leaveOut] = LeaveOutDrops.use();
    const [count] = CountDrops.use();
    const isLeftOut = run.standing === DropRunStanding.leftOut;
    const change = async () => setMessage(failure(await Object.assign(isLeftOut ? count : leaveOut, { runId: run.id }).execute()));
    return (
        <tr>
            <td><strong>{run.areaName}</strong><p className='quiet'>{formatDateTime(run.startedAt)}{run.strategy && `, ${run.strategy}`}</p></td>
            <td className='r'>{formatWhole(run.drops)}</td>
            <td className={run.standing === DropRunStanding.counts ? 'good' : 'quiet'}>{standings[run.standing]}{message && <p role='alert' className='bad'>{message}</p>}</td>
            <td>{run.standing !== DropRunStanding.notLogged && <Button size='small' text label={isLeftOut ? 'Count' : 'Leave out'} aria-label={`${isLeftOut ? 'Count' : 'Leave out'} ${run.areaName}, ${formatDateTime(run.startedAt)}`} onClick={() => void change()} />}</td>
        </tr>
    );
};

export const MapsThatCount = ({ runs }: { runs: DropRun[] }) => {
    const [shown, setShown] = useState(step);
    return (
        <Section title='Which maps count, and why'>
            <p className='drop-lead'>If you only noted the maps where something good fell, every map would look lucky. And a map you did not log looks the same as one that gave nothing. So only whole maps between start and stop count, chosen before you knew what would drop. Did you forget to note drops in one? Leave it out, but not because it was a poor map: that would make your rates too high.</p>
            {runs.length === 0 ? <Notice title='No maps yet'>Maps show up here by themselves once one of your characters opens a waystone.</Notice> : (
                <>
                    <div className='table-scroll'><table className='ledger'>
                        <thead><tr><th>Map</th><th className='r'>Drops</th><th>Counts</th><th><span className='sr-only'>Change</span></th></tr></thead>
                        <tbody>{runs.slice(0, shown).map(run => <MapRow key={run.id} run={run} />)}</tbody>
                    </table></div>
                    {runs.length > shown && <p className='rate-body'><Button outlined label={`Show ${Math.min(step, runs.length - shown)} more`} onClick={() => setShown(shown + step)} /></p>}
                </>
            )}
        </Section>
    );
};
