import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { Link } from 'react-router-dom';
import { MyRewardChecklists } from '../Campaign/Rewards/Checking/Checking';
import { failure } from '../Ui/failure';
import { NotePanelResistances } from './Resistances/Panel/Panel';
import { NoteResistanceSources } from './Resistances/Sources/Sources';

const elements = ['fire', 'cold', 'lightning', 'chaos'] as const;

/** Takes the numbers the almanac cannot know: the character panel's, or the penalty and what is not from gear. */
export const ResistanceForm = ({ character, onDone }: { character: string; onDone: () => void }) => {
    const [way, setWay] = useState<'panel' | 'sources'>('panel');
    const [penalty, setPenalty] = useState('');
    const [typed, setTyped] = useState({ fire: '', cold: '', lightning: '', chaos: '' });
    const [message, setMessage] = useState('');
    const [panel] = NotePanelResistances.use();
    const [sources] = NoteResistanceSources.use();
    const [checklists] = MyRewardChecklists.use();
    const rewards = checklists.data?.find(list => list.id === character)?.resistances;
    const useTicks = () => {
        if (rewards) setTyped({ fire: String(rewards.fire), cold: String(rewards.cold), lightning: String(rewards.lightning), chaos: String(rewards.chaos) });
    };
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const values = { character, fire: Number(typed.fire || 0), cold: Number(typed.cold || 0), lightning: Number(typed.lightning || 0), chaos: Number(typed.chaos || 0) };
        const result = way === 'panel'
            ? await Object.assign(panel, values).execute()
            : await Object.assign(sources, { ...values, penalty: Number(penalty || 0) }).execute();
        setMessage(failure(result));
        if (result.isSuccess) onDone();
    };
    return (
        <form onSubmit={event => void submit(event)} style={{ marginTop: '1rem' }}>
            <div className='bar'>
                <div className='field'>
                    <label htmlFor='resistance-way'>What you want to type</label>
                    <select id='resistance-way' className='plain' value={way} onChange={event => setWay(event.target.value as 'panel' | 'sources')}>
                        <option value='panel'>What the character panel shows</option>
                        <option value='sources'>The penalty and what is not from gear</option>
                    </select>
                </div>
                {way === 'sources' && <div className='field'><label htmlFor='resistance-penalty'>Campaign penalty</label><input id='resistance-penalty' className='plain' type='number' min='0' max='200' step='any' required value={penalty} onChange={event => setPenalty(event.target.value)} style={{ width: '8rem' }} /></div>}
                {elements.map(element => (
                    <div key={element} className='field'>
                        <label htmlFor={`resistance-${element}`} style={{ textTransform: 'capitalize' }}>{element}</label>
                        <input id={`resistance-${element}`} className='plain' type='number' min='-500' max='500' step='any' required={way === 'panel'} value={typed[element]} onChange={event => setTyped({ ...typed, [element]: event.target.value })} style={{ width: '6rem' }} />
                    </div>
                ))}
                <Button type='submit' label='Save' />
            </div>
            {way === 'sources' && rewards && <p className='quiet'>
                From <Link to='/rewards'>ticked rewards</Link>: {rewards.fire}% fire, {rewards.cold}% cold, {rewards.lightning}% lightning, {rewards.chaos}% chaos.{' '}
                <Button type='button' size='small' variant='outline' label='Use ticked rewards' onClick={useTicks} />
            </p>}
            <p className='quiet'>{way === 'panel'
                ? 'Put every item you wear in its slot first. If the panel shows a second number in parentheses, type that one: it is the total before the maximum.'
                : 'The penalty lowers fire, cold and lightning. Type it without a minus. In the other fields, type what passives, quests and anything else but gear give.'}</p>
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
