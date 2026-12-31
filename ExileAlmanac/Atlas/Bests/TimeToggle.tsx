import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { CountTime } from './Counting/Counting';
import { LeaveTimeOut } from './LeavingOut/LeavingOut';
import { mayBeBest } from './times';
import { TimeStanding } from './TimeStanding';

/** Lets the player overrule whether a finished time counts, since the log does not say whether an area was completed. */
export const TimeToggle = ({ id, name, standing }: { id: string; name: string; standing: TimeStanding }) => {
    const [count] = CountTime.use();
    const [leaveOut] = LeaveTimeOut.use();
    const [message, setMessage] = useState('');
    if (standing === TimeStanding.unknown || standing === TimeStanding.unfinished) return null;
    const counts = mayBeBest(standing);
    const change = async () => setMessage(failure(await Object.assign(counts ? leaveOut : count, { timedRunId: id }).execute()));
    return (
        <>
            <Button type='button' text size='small' label={counts ? 'Leave time out' : 'Count time'} aria-label={`${counts ? 'Leave out' : 'Count'} the time in ${name}`} onClick={() => void change()} />
            {message && <span role='alert' className='bad'>{message}</span>}
        </>
    );
};
