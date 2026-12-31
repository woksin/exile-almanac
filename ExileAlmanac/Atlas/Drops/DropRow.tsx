import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { formatDateTime, formatPercent, formatWhole } from '../../Ui/format';
import { TakeBackDrop } from './Correcting/Correcting';
import type { LoggedDrop } from './Listing/Listing';
import type { DropRun } from './Maps/Maps';
import { MoveDrop } from './Moving/Moving';

const Today = ({ drop, money }: { drop: LoggedDrop; money: Money }) => {
    if (drop.nowDivine == null) return <span className='quiet'>no price</span>;
    const change = drop.thenDivine ? drop.nowDivine / drop.thenDivine - 1 : 0;
    return <>{money.format(drop.nowDivine)}{Math.abs(change) >= 0.01 && <span className={change > 0 ? 'good' : 'bad'}> {formatPercent(change)}</span>}</>;
};

export const DropRow = ({ drop, runs, money }: { drop: LoggedDrop; runs: DropRun[]; money: Money }) => {
    const [moving, setMoving] = useState(false);
    const [runId, setRunId] = useState(drop.runId);
    const [message, setMessage] = useState('');
    const [move] = MoveDrop.use();
    const [takeBack] = TakeBackDrop.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(move, { dropId: drop.id, runId }).execute();
        setMessage(failure(result));
        if (result.isSuccess) setMoving(false);
    };
    const remove = async () => setMessage(failure(await Object.assign(takeBack, { dropId: drop.id }).execute()));
    const field = `move-${String(drop.id)}`;
    return (
        <>
            <tr>
                <td>{drop.count > 1 && `${formatWhole(drop.count)} × `}<strong>{drop.title}</strong>{drop.name !== drop.title && <p className='quiet'>{drop.name}</p>}</td>
                <td>{drop.areaName || <span className='quiet'>unknown map</span>}<p className='quiet'>{formatDateTime(drop.foundAt)}</p></td>
                <td className='r'>{drop.thenDivine == null ? <span className='quiet'>not known</span> : money.format(drop.thenDivine)}</td>
                <td className='r'><Today drop={drop} money={money} /></td>
                <td><div className='page-actions'>
                    <Button size='small' text label='Move' aria-label={`Move ${drop.title} to another map`} aria-expanded={moving} onClick={() => { setRunId(drop.runId); setMessage(''); setMoving(!moving); }} />
                    <Button size='small' text label='Remove' aria-label={`Remove ${drop.title}`} onClick={() => void remove()} />
                </div></td>
            </tr>
            {(moving || message) && (
                <tr><td colSpan={5}>
                    {moving && (
                        <form className='bar' onSubmit={event => void submit(event)}>
                            <div className='field'>
                                <label htmlFor={field}>It dropped in</label>
                                <select id={field} className='plain' value={runId} onChange={event => setRunId(event.target.value)}>
                                    {!runs.some(run => run.id === drop.runId) && <option value={drop.runId}>{drop.areaName || 'An unknown map'} (now)</option>}
                                    {runs.map(run => <option key={run.id} value={run.id}>{run.areaName}, {formatDateTime(run.startedAt)}</option>)}
                                </select>
                            </div>
                            <Button type='submit' label='Move drop' disabled={runId === drop.runId} />
                            <Button text label='Cancel' onClick={() => setMoving(false)} />
                        </form>
                    )}
                    {message && <p role='alert' className='bad'>{message}</p>}
                </td></tr>
            )}
        </>
    );
};
