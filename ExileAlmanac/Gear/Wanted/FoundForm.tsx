import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { FindWantedItem } from './Finding/Finding';
import type { WantedItem } from './Listing/Listing';

export const priceCanConvert = (prices: PriceLine[] | undefined, unit: RealUnit) =>
    unit === 'divine' || !!prices?.some(line => line.id === (unit === 'chaos' ? 'CurrencyRerollRare' : 'CurrencyAddModToRare') && line.divine > 0);

export const FoundForm = ({ wish, paste, money, canConvert, onDone, onFound, fixedCopy }: {
    wish: WantedItem; paste: string; money: Money; canConvert: (unit: RealUnit) => boolean; onDone: () => void; onFound?: () => void; fixedCopy?: boolean;
}) => {
    const [text, setText] = useState(paste);
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [message, setMessage] = useState('');
    const [find] = FindWantedItem.use();
    const id = String(wish.id);
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        if (amount !== '' && !canConvert(unit)) { setMessage('There is no rate for this currency yet. Enter the price in Divine Orbs.'); return; }
        const result = await Object.assign(find, { wishId: wish.id, text, paidDivine: amount === '' ? undefined : money.toDivine(Number(amount), unit) }).execute();
        setMessage(failure(result));
        if (result.isSuccess) { onFound?.(); onDone(); }
    };
    return (
        <form onSubmit={event => void submit(event)}>
            {!fixedCopy && <div className='field'><label htmlFor={`found-${id}`}>Copied item</label><textarea id={`found-${id}`} className='plain' required rows={4} spellCheck={false} value={text} onChange={event => setText(event.target.value)} /></div>}
            <div className='bar'><PriceInput id={`paid-${id}`} label='Paid (optional)' amount={amount} unit={unit} optional onAmount={setAmount} onUnit={setUnit} />
                <Button label='Record found item' type='submit' /><Button text type='button' label='Cancel' onClick={onDone} /></div>
            {message && <p className='bad' role='alert'>{message}</p>}
        </form>
    );
};
