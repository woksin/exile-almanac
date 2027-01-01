import { useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { readCopiedItems } from '../Items/readItem';
import { OfferItem } from './Offering/Offering';

export const OfferForm = ({ league, money, copy, onOffered }: { league: string; money: Money; copy?: string; onOffered?: () => void }) => {
    const [draft, setText] = useState('');
    const text = copy ?? draft;
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [message, setMessage] = useState('');
    const [command] = OfferItem.use();
    const item = useMemo(() => readCopiedItems(text)[0], [text]);
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        Object.assign(command, { saleId: Guid.create(), league, itemText: text, askingDivine: money.toDivine(Number(amount), unit) });
        const result = await command.execute();
        setMessage(failure(result));
        if (result.isSuccess) { setText(''); setAmount(''); onOffered?.(); }
    };
    return (
        <form onSubmit={event => void submit(event)}>
            {copy === undefined && <div className='field' style={{ marginBottom: '0.9rem' }}>
                <label htmlFor='offer-text'>The item, copied in the game with Ctrl+C</label>
                <textarea id='offer-text' className='plain' rows={item ? 4 : 3} required value={text} onChange={event => setText(event.target.value)} />
                <p className='quiet' role='status'>{item ? `${item.name}${item.base ? `, ${item.base}` : ''} (${item.rarity})` : text ? 'This does not look like a copied item.' : ''}</p>
            </div>}
            <div className='bar'>
                <PriceInput id='offer-price' label='Asking price' amount={amount} unit={unit} onAmount={setAmount} onUnit={setUnit} />
                <Button type='submit' label='Add to sales' disabled={!item} />
            </div>
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
