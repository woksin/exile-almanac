import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { failure } from '../Ui/failure';
import { formatDateTime } from '../Ui/format';
import { Section } from '../Ui/Page';
import { allSlots, formatStat, slotLabels, statLabels } from './gearLabels';
import type { GearSlot } from './GearSlot';
import { AboutNumbers, ItemNumbersSummary } from './ItemNumbersSummary';
import { ItemsInNotebook, type KeptItem } from './Notebook/Notebook';
import { TakeOffItem } from './TakingOff/TakingOff';
import { WearForm } from './WearForm';
import type { CharacterGear, WornItem } from './Worn/Worn';

const FillSlot = ({ character, slot, items, onDone }: { character: string; slot: GearSlot; items: KeptItem[]; onDone: () => void }) => {
    const fitting = items.filter(item => item.slots.includes(slot));
    const [chosen, setChosen] = useState('');
    const item = fitting.find(one => String(one.id) === chosen) ?? fitting[0];
    if (!item) return <p className='quiet'>Nothing in the notebook fits here. Paste an item below, choose this slot, and say you wear it.</p>;
    return (
        <>
            <div className='bar'><div className='field'><label htmlFor={`fill-${slot}`}>From the notebook</label><select id={`fill-${slot}`} className='plain' value={String(item.id)} onChange={event => setChosen(event.target.value)} style={{ maxWidth: '100%' }}>{fitting.map(one => <option key={String(one.id)} value={String(one.id)}>{one.item.name}{one.item.base ? `, ${one.item.base}` : ''}</option>)}</select></div></div>
            <WearForm key={String(item.id)} itemId={item.id} characters={[character]} slots={[slot]} onDone={onDone} />
        </>
    );
};

const Slot = ({ character, slot, worn, items }: { character: string; slot: GearSlot; worn?: WornItem; items: KeptItem[] }) => {
    const [open, setOpen] = useState(false);
    const [message, setMessage] = useState('');
    const [command] = TakeOffItem.use();
    const takeOff = async () => { if (worn) setMessage(failure(await Object.assign(command, { itemId: worn.itemId }).execute())); };
    return (
        <li className='offer'>
            <div className='offer-line'>
                <div><p className='quiet'>{slotLabels[slot]}</p><h3>{worn?.item.name ?? 'Nothing noted'}</h3></div>
                <div>{worn && <><p>{worn.gives.map(total => `${statLabels[total.stat]} ${formatStat(total.stat, total.value)}`).join(', ') || (worn.numbers ? '' : 'Adds nothing to the totals')}</p><p className='quiet'>Since {formatDateTime(worn.since)}{worn.level > 0 && `, level ${worn.level}`}</p></>}</div>
                <div className='page-actions'>
                    <Button outlined size='small' label={worn ? 'Change' : 'Fill'} aria-label={`${worn ? 'Change' : 'Fill'} ${slotLabels[slot].toLowerCase()}`} aria-expanded={open} onClick={() => setOpen(!open)} />
                    {worn && <Link to={`/wanted?from=${String(worn.itemId)}&character=${encodeURIComponent(character)}`}>Wish from this item</Link>}
                    {worn && <Button outlined size='small' label='Take off' aria-label={`Take off ${worn.item.name}`} onClick={() => void takeOff()} />}
                </div>
            </div>
            <ItemNumbersSummary numbers={worn?.numbers} />
            {open && <FillSlot character={character} slot={slot} items={items} onDone={() => setOpen(false)} />}
            {message && <p role='alert' className='bad'>{message}</p>}
        </li>
    );
};

export const WornSection = ({ gear }: { gear: CharacterGear }) => {
    const [items] = ItemsInNotebook.use({});
    return (
        <Section title='Worn now' note='Only item classes the almanac knows as worn have a slot here. Flasks, charms, jewels and new classes do not.'>
            <ul className='offers'>{allSlots.map(slot => <Slot key={slot} character={gear.id} slot={slot} worn={gear.worn.find(worn => worn.slot === slot)} items={items.data ?? []} />)}</ul>
            {gear.worn.some(worn => worn.numbers) && <div style={{ marginTop: '1rem' }}><AboutNumbers /></div>}
        </Section>
    );
};
