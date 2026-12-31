import { useState } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../Ui/failure';
import { slotLabels } from './gearLabels';
import type { GearSlot } from './GearSlot';
import { PutOnItem } from './PuttingOn/PuttingOn';

interface WearFormProps { itemId: Guid; characters: string[]; slots: GearSlot[]; onDone: () => void }

/** Puts an item from the notebook on one of the player's characters. */
export const WearForm = ({ itemId, characters, slots, onDone }: WearFormProps) => {
    const [character, setCharacter] = useState(characters[0]);
    const [slot, setSlot] = useState(slots[0]);
    const [since, setSince] = useState('');
    const [message, setMessage] = useState('');
    const [command] = PutOnItem.use();
    const id = String(itemId);
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(command, { itemId, character, slot, since: since ? new Date(since) : undefined }).execute();
        setMessage(failure(result));
        if (result.isSuccess) onDone();
    };
    return (
        <form className='bar' onSubmit={event => void submit(event)}>
            <div className='field'><label htmlFor={`who-${id}`}>Character</label><select id={`who-${id}`} className='plain' value={character} onChange={event => setCharacter(event.target.value)}>{characters.map(name => <option key={name}>{name}</option>)}</select></div>
            <div className='field'><label htmlFor={`slot-${id}`}>Slot</label><select id={`slot-${id}`} className='plain' value={slot} onChange={event => setSlot(Number(event.target.value))}>{slots.map(one => <option key={one} value={one}>{slotLabels[one]}</option>)}</select></div>
            <div className='field'><label htmlFor={`since-${id}`}>Since (empty for now)</label><input id={`since-${id}`} className='plain' type='datetime-local' value={since} onChange={event => setSince(event.target.value)} /></div>
            <Button type='submit' label='Wear it' />
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
