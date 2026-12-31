import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDateTime } from '../../Ui/format';
import { formatClock } from '../Bests/times';
import type { BossTry } from './Fights/Fights';
import { TakeBackBossDefeat } from './TakingBack/TakingBack';
import { RecordBossDefeat } from './Winning/Winning';

const outcome = (attempt: BossTry) => {
    if (attempt.won) return <><span className='good'>Won</span>{attempt.note && <p className='quiet'>{attempt.note}</p>}</>;
    if (!attempt.over) return <span className='quiet'>may not be over</span>;
    return attempt.mayBeWin ? <span className='quiet'>may be a win</span> : null;
};

export const TryRow = ({ attempt, number, name }: { attempt: BossTry; number: number; name: string }) => {
    const [marking, setMarking] = useState(false);
    const [note, setNote] = useState('');
    const [message, setMessage] = useState('');
    const [record] = RecordBossDefeat.use();
    const [takeBack] = TakeBackBossDefeat.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(record, { tryId: attempt.id, note }).execute();
        setMessage(failure(result));
        if (result.isSuccess) {
            setMarking(false);
            setNote('');
        }
    };
    const undo = async () => setMessage(failure(await Object.assign(takeBack, { tryId: attempt.id }).execute()));
    const noteId = `win-${attempt.id}`;
    return (
        <>
            <tr>
                <td>{number}</td>
                <td>{formatDateTime(attempt.startedAt)}</td>
                <td className='r'>{formatClock(attempt.seconds)}</td>
                <td className='r'>{attempt.entries}</td>
                <td className='r bad'>{attempt.deaths || ''}</td>
                <td>{attempt.character || <span className='quiet'>not known</span>}{(attempt.characterLevel > 0 || attempt.characterAssumed) && <p className='quiet'>{[attempt.characterLevel > 0 && `level ${attempt.characterLevel}`, attempt.character && attempt.characterAssumed && 'probably this character'].filter(Boolean).join(', ')}</p>}</td>
                <td className='r'>{attempt.areaLevel}</td>
                <td>{outcome(attempt)}</td>
                <td className='r'>{attempt.won
                    ? <Button text size='small' label='Take back' aria-label={`Take back the win on try ${number} in ${name}`} onClick={() => void undo()} />
                    : <Button outlined size='small' label='I won' aria-label={`Mark try ${number} in ${name} as a win`} aria-expanded={marking} onClick={() => setMarking(!marking)} />}</td>
            </tr>
            {(marking && !attempt.won || message) && (
                <tr><td colSpan={9}>
                    {marking && !attempt.won && (
                        <form className='bar' onSubmit={event => void submit(event)}>
                            <div className='field' style={{ flex: '1 1 14rem' }}><label htmlFor={noteId}>What worked (optional)</label><input id={noteId} className='plain' maxLength={500} value={note} onChange={event => setNote(event.target.value)} /></div>
                            <Button type='submit' label='Save the win' />
                        </form>
                    )}
                    {message && <p role='alert' className='bad'>{message}</p>}
                </td></tr>
            )}
        </>
    );
};
