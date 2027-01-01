import { useState } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import type { useMarket } from '../../Market/useMarket';
import { failure } from '../../Ui/failure';
import { formatDateTime } from '../../Ui/format';
import { OfferForm } from '../../Vault/Sales/OfferForm';
import { notSaid } from '../chosenOrigin';
import { slotLabels } from '../gearLabels';
import type { GearSlot } from '../GearSlot';
import { keepCopiedItem } from '../keepCopiedItem';
import { KeepItem } from '../Keeping/Keeping';
import { OriginFields } from '../OriginFields';
import { PutOnItem } from '../PuttingOn/PuttingOn';
import type { NotebookCopy } from './LookingAt';

interface ActionsProps {
    text: string;
    existing?: NotebookCopy;
    market: ReturnType<typeof useMarket>;
    character: string;
    slots: GearSlot[];
}

export const CopiedItemActions = ({ text, existing, market, character, slots }: ActionsProps) => {
    const [keep] = KeepItem.use();
    const [putOn] = PutOnItem.use();
    const [kept, setKept] = useState<{ id: Guid; at: Date }>();
    const [chosen, setChosen] = useState(notSaid);
    const [slot, setSlot] = useState(slots[0]);
    const [form, setForm] = useState<'keep' | 'wear' | 'offer'>();
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState('');
    const [saved, setSaved] = useState('');
    const known = kept ?? (existing && { id: existing.id, at: existing.keptAt });
    const { league, money } = market;

    const save = async (wear: boolean) => {
        setBusy(true);
        setMessage('');
        setSaved('');
        try {
            let itemId = known?.id;
            if (!itemId) {
                const added = await keepCopiedItem(keep, text, league, chosen, money);
                if (!added.result.isSuccess) { setMessage(failure(added.result)); return; }
                itemId = added.itemId;
                setKept({ id: itemId, at: new Date() });
                setSaved('Kept in the notebook.');
            }
            if (wear) {
                const worn = await Object.assign(putOn, { itemId, character, slot, since: undefined }).execute();
                if (!worn.isSuccess) { setMessage(failure(worn)); return; }
                setSaved(`Recorded in ${character}’s ${slotLabels[slot].toLowerCase()} slot.`);
            }
            setForm(undefined);
        } catch {
            setMessage('That could not be saved. Try again.');
        } finally {
            setBusy(false);
        }
    };
    const toggle = (next: typeof form) => { setForm(form === next ? undefined : next); setMessage(''); setSaved(''); };
    return (
        <div className='item-actions'>
            {known ? <p className='quiet'>{kept ? 'In the notebook' : 'A matching copy is in the notebook'} since {formatDateTime(known.at)}.</p> :
                slots.length > 0 && <p className='quiet'>No matching copy found in the notebook.</p>}
            <div className='bar'>
                {!known && <Button outlined label='Keep in the notebook' disabled={busy} aria-expanded={form === 'keep'} onClick={() => toggle('keep')} />}
                {character && slots.length > 0 && <Button outlined label='I wear this' disabled={busy} aria-expanded={form === 'wear'} onClick={() => toggle('wear')} />}
                <Button outlined label='Offer for sale' disabled={busy} aria-expanded={form === 'offer'} onClick={() => toggle('offer')} />
            </div>
            {(form === 'keep' && !known || form === 'wear' && character) && <form className='bar' onSubmit={event => { event.preventDefault(); if (!busy) void save(form === 'wear'); }}>
                {form === 'wear' && <div className='field'><label htmlFor='item-wear-slot'>Slot for {character}</label>
                    <select id='item-wear-slot' className='plain' value={slot} onChange={event => setSlot(Number(event.target.value))}>
                        {slots.map(slot => <option key={slot} value={slot}>{slotLabels[slot]}</option>)}
                    </select></div>}
                {!known && <OriginFields id='item-copy-origin' league={league} chosen={chosen} onChange={setChosen} />}
                <Button type='submit' disabled={busy} label={form === 'keep' ? 'Keep item' : 'Record worn item'} />
            </form>}
            {form === 'offer' && <OfferForm copy={text} league={league} money={money} onOffered={() => { setForm(undefined); setSaved('Added to sales.'); }} />}
            {saved && <p role='status' className='good'>{saved}</p>}
            {message && <p role='alert' className='bad'>{message}</p>}
        </div>
    );
};
