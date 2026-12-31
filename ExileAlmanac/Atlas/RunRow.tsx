import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import type { Money } from '../Market/units';
import { failure } from '../Ui/failure';
import { formatDateTime, formatDuration, plural } from '../Ui/format';
import { PriceInput, type RealUnit } from '../Ui/PriceInput';
import { standingNote } from './Bests/times';
import { TimeToggle } from './Bests/TimeToggle';
import type { MapRun } from './Runs/Listing/Listing';
import { NoteRun } from './Runs/Noting/Noting';
import type { WaystoneUse } from './Waystones';

export const RunRow = ({ run, money, waystone }: { run: MapRun; money: Money; waystone?: WaystoneUse }) => {
    const [editing, setEditing] = useState(false);
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('exalted');
    const [note, setNote] = useState('');
    const [message, setMessage] = useState('');
    const [command] = NoteRun.use();
    const open = () => {
        const start: RealUnit = run.yieldDivine >= 1 ? 'divine' : 'exalted';
        setUnit(start);
        setAmount(run.hasYield ? String(Number(money.inUnit(run.yieldDivine, start).toPrecision(4))) : '');
        setNote(run.note);
        setMessage('');
        setEditing(true);
    };
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(command, { runId: run.id, yieldDivine: money.toDivine(Number(amount), unit), note }).execute();
        setMessage(failure(result));
        if (result.isSuccess) setEditing(false);
    };
    return (
        <>
            <tr>
                <td><strong>{run.areaName}</strong>{run.note && <p className='quiet'>{run.note}</p>}{waystone && waystone.modifiers.length > 0 && <details className='run-waystone'><summary>Waystone, {plural(waystone.modifiers.length, 'modifier')}</summary><ul>{waystone.modifiers.map((line, index) => <li key={index}>{line}</li>)}</ul></details>}</td>
                <td className='r'>{run.areaLevel}</td>
                <td>{formatDateTime(run.startedAt)}</td>
                <td className='r'>{formatDuration(run.seconds)}{standingNote[run.standing] && <p className='quiet'>{standingNote[run.standing]}</p>}</td>
                <td className='r'>{run.entries}</td>
                <td className='r bad'>{run.deaths || ''}</td>
                <td>{run.strategy}</td>
                <td className='r'>{run.hasYield ? money.format(run.yieldDivine) : ''}</td>
                <td className='r'><Button text size='small' label={run.hasYield ? 'Edit' : 'Note'} aria-label={`Note what ${run.areaName} gave, or whether its time counts`} aria-expanded={editing} onClick={() => editing ? setEditing(false) : open()} /></td>
            </tr>
            {editing && (
                <tr><td colSpan={9}>
                    <form className='bar' onSubmit={event => void submit(event)}>
                        <PriceInput id={`yield-${run.id}`} label='What it gave' amount={amount} unit={unit} onAmount={setAmount} onUnit={setUnit} />
                        <div className='field' style={{ flex: '1 1 14rem' }}><label htmlFor={`note-${run.id}`}>Note (optional)</label><input id={`note-${run.id}`} className='plain' maxLength={500} value={note} onChange={event => setNote(event.target.value)} /></div>
                        <Button type='submit' label='Save' />
                        <TimeToggle id={run.id} name={run.areaName} standing={run.standing} />
                    </form>
                    {message && <p role='alert' className='bad'>{message}</p>}
                </td></tr>
            )}
        </>
    );
};
