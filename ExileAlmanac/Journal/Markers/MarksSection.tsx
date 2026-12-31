import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { formatDate } from '../../Ui/format';
import { failure } from '../../Ui/failure';
import { dayKey, dayStart, useMarkers } from '../../Ui/marks';
import { MarkDay } from './Marking/Marking';
import { WithdrawDayMark } from './Withdrawing/Withdrawing';

/** Marks a day, and takes marks back. */
export const MarksSection = () => {
    const markers = useMarkers();
    const [day, setDay] = useState(() => dayKey(new Date()));
    const [what, setWhat] = useState('');
    const [message, setMessage] = useState('');
    const [mark] = MarkDay.use();
    const [withdraw] = WithdrawDayMark.use();
    const own = markers.filter(marker => marker.marked).reverse();
    const save = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(mark, { markId: Guid.create(), day, what }).execute();
        setMessage(failure(result));
        if (result.isSuccess) setWhat('');
    };
    return (
        <details style={{ marginTop: '0.75rem' }}>
            <summary>Mark a day that may explain why your numbers move</summary>
            <p className='quiet' style={{ margin: '0.75rem 0' }}>A patch, a new controller, a holiday. It shows as a line on every chart over time.</p>
            <form className='bar' onSubmit={event => void save(event)}>
                <div className='field'><label htmlFor='mark-day'>Day</label><input id='mark-day' className='plain' type='date' required value={day} onChange={event => setDay(event.target.value)} /></div>
                <div className='field' style={{ flex: '1 1 16rem' }}><label htmlFor='mark-what'>What happened</label><input id='mark-what' className='plain' required maxLength={80} value={what} onChange={event => setWhat(event.target.value)} /></div>
                <Button type='submit' label='Mark this day' />
            </form>
            {message && <p role='alert' className='bad'>{message}</p>}
            {own.length > 0 && (
                <details>
                    <summary>Your marks ({own.length})</summary>
                    <ul className='plain-list'>
                        {own.map(marker => (
                            <li key={marker.id} className='bar'>
                                <span>{formatDate(dayStart(marker.day))}: {marker.what}</span>
                                <Button outlined label='Withdraw' aria-label={`Withdraw ${marker.what}`} onClick={() => void Object.assign(withdraw, { markId: Guid.parse(marker.id) }).execute().then(result => setMessage(failure(result)))} />
                            </li>
                        ))}
                    </ul>
                </details>
            )}
            <p className='quiet'>A league start is added on its own when the almanac saw trade begin. It is worked out from the prices, not an announced date, and leagues older than the almanac’s first look are not marked.</p>
        </details>
    );
};
