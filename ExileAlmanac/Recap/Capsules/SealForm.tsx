import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import type { CharacterSummary } from '../../Journal/Characters/Listing/Listing';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import { PriceDirection } from '../../Market/Watches/PriceDirection';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { CapsuleKey } from './CapsuleKey';
import { divineOrb, formatQuote } from './capsuleText';
import { SealCapsule } from './Sealing/Sealing';

interface SealFormProps { league: string; prices: PriceLine[]; money: Money; characters: CharacterSummary[] }

const tomorrow = () => {
    const day = new Date();
    day.setDate(day.getDate() + 1);
    return `${day.getFullYear()}-${String(day.getMonth() + 1).padStart(2, '0')}-${String(day.getDate()).padStart(2, '0')}`;
};

export const SealForm = ({ league, prices, money, characters }: SealFormProps) => {
    const [command] = SealCapsule.use();
    const [note, setNote] = useState('');
    const [key, setKey] = useState(CapsuleKey.date);
    const [date, setDate] = useState('');
    const [character, setCharacter] = useState('');
    const [level, setLevel] = useState('');
    const [item, setItem] = useState('');
    const [direction, setDirection] = useState(PriceDirection.atLeast);
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [message, setMessage] = useState('');
    const [failed, setFailed] = useState(false);

    const line = prices.find(price => price.name.toLowerCase() === item.trim().toLowerCase());
    const inExalted = line?.id === divineOrb;
    const exalted = money.inUnit(1, 'exalted');
    const chosen = character || characters[0]?.id || '';

    const say = (text: string, problem: boolean) => { setMessage(text); setFailed(problem); };
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        if (key === CapsuleKey.price && !line) { say(`There is no item called “${item}” among the prices. Choose one from the list.`, true); return; }
        const result = await Object.assign(command, {
            capsuleId: Guid.create(), note, key, league,
            opensAt: key === CapsuleKey.date ? new Date(`${date}T00:00`) : undefined,
            character: key === CapsuleKey.level ? chosen : '',
            level: key === CapsuleKey.level ? Number(level) : 0,
            itemId: key === CapsuleKey.price ? line!.id : '',
            direction: key === CapsuleKey.price ? direction : PriceDirection.unknown,
            price: key !== CapsuleKey.price ? 0 : inExalted ? Number(amount) : money.toDivine(Number(amount), unit)
        }).execute();
        say(result.isSuccess ? 'Sealed.' : failure(result), !result.isSuccess);
        if (result.isSuccess) { setNote(''); setAmount(''); setLevel(''); }
    };

    return (
        <form onSubmit={event => void submit(event)}>
            <div className='field' style={{ marginBottom: '0.9rem' }}>
                <label htmlFor='capsule-note'>A note or a prediction</label>
                <textarea id='capsule-note' className='plain' rows={4} required maxLength={1000} placeholder='I will reach level 95 before the new year.' value={note} onChange={event => setNote(event.target.value)} />
            </div>
            <div className='bar'>
                <div className='field'><label htmlFor='capsule-key'>Open it</label>
                    <select id='capsule-key' className='plain' value={key} onChange={event => { setKey(Number(event.target.value)); setMessage(''); }}>
                        <option value={CapsuleKey.date}>on a date</option>
                        <option value={CapsuleKey.level} disabled={characters.length === 0}>at a level</option>
                        <option value={CapsuleKey.price} disabled={prices.length === 0}>at a price</option>
                    </select>
                </div>
                {key === CapsuleKey.date && <div className='field'><label htmlFor='capsule-date'>Date</label><input id='capsule-date' className='plain' type='date' required min={tomorrow()} value={date} onChange={event => setDate(event.target.value)} /></div>}
                {key === CapsuleKey.level && <>
                    <div className='field'><label htmlFor='capsule-character'>Character</label><select id='capsule-character' className='plain' value={chosen} onChange={event => setCharacter(event.target.value)}>{characters.map(one => <option key={one.id} value={one.id}>{one.id}{one.level > 0 && `, level ${one.level}`}</option>)}</select></div>
                    <div className='field'><label htmlFor='capsule-level'>Level</label><input id='capsule-level' className='plain' type='number' min={2} max={100} required value={level} onChange={event => setLevel(event.target.value)} style={{ width: '6rem' }} /></div>
                </>}
                {key === CapsuleKey.price && <>
                    <div className='field'><label htmlFor='capsule-item'>Item</label><input id='capsule-item' className='plain' list='capsule-items' required autoComplete='off' value={item} onChange={event => setItem(event.target.value)} style={{ width: '16rem', maxWidth: '100%' }} /></div>
                    <datalist id='capsule-items'>{prices.map(price => <option key={price.id} value={price.name} />)}</datalist>
                    <div className='field'><label htmlFor='capsule-direction'>Costs</label><select id='capsule-direction' className='plain' value={direction} onChange={event => setDirection(Number(event.target.value))}><option value={PriceDirection.atLeast}>at least</option><option value={PriceDirection.atMost}>at most</option></select></div>
                    {inExalted
                        ? <div className='field'><label htmlFor='capsule-price'>Exalted Orbs</label><input id='capsule-price' className='plain' type='number' min='0' step='any' required value={amount} onChange={event => setAmount(event.target.value)} style={{ width: '8rem' }} /></div>
                        : <PriceInput id='capsule-price' label='Price' amount={amount} unit={unit} onAmount={setAmount} onUnit={setUnit} />}
                </>}
                <Button type='submit' label='Seal it' />
            </div>
            {key === CapsuleKey.price && line && <p className='quiet'>{line.name} costs {formatQuote(line.id, inExalted ? exalted : line.divine, money)} now.</p>}
            <p role={failed ? 'alert' : 'status'} className={failed ? 'bad' : 'good'}>{message}</p>
        </form>
    );
};
