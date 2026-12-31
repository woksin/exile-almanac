import { useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import type { HeldItem } from '../Worth/Listing/Listing';
import { StartSaving } from './Starting/Starting';

interface StartFormProps { league: string; prices: PriceLine[]; held: HeldItem[]; money: Money }

// Offered even when the last count had none of them.
const common = ['CurrencyModValues', 'CurrencyAddModToRare', 'CurrencyRerollRare'];

/** Names something to save for, and which part of the vault counts towards it. */
export const StartForm = ({ league, prices, held, money }: StartFormProps) => {
    const [kind, setKind] = useState<'item' | 'sum'>('item');
    const [name, setName] = useState('');
    const [count, setCount] = useState('1');
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [some, setSome] = useState(false);
    const [only, setOnly] = useState<string[]>([]);
    const [message, setMessage] = useState('');
    const [command] = StartSaving.use();
    const byName = useMemo(() => new Map(prices.map(line => [line.name.toLowerCase(), line])), [prices]);
    const wanted = byName.get(name.trim().toLowerCase());
    const choices = useMemo(() => {
        const ids = new Set([...common, ...held.map(item => item.itemId)]);
        return prices.filter(line => ids.has(line.id)).sort((one, other) => one.name.localeCompare(other.name));
    }, [prices, held]);

    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        if (kind === 'item' && !wanted) { setMessage('No price is known for that name. Pick one from the list, or save for a sum instead.'); return; }
        if (some && only.length === 0) { setMessage('Pick at least one item that counts, or let everything count.'); return; }
        Object.assign(command, {
            savingId: Guid.create(), league, onlyItemIds: some ? only : [],
            itemId: kind === 'item' ? wanted!.id : '', count: kind === 'item' ? Number(count) : 1,
            name: kind === 'item' ? '' : name, divine: kind === 'item' ? 0 : money.toDivine(Number(amount), unit)
        });
        const result = await command.execute();
        setMessage(failure(result));
        if (result.isSuccess) { setName(''); setCount('1'); setAmount(''); setSome(false); setOnly([]); }
    };

    return (
        <form className='saving-form' onSubmit={event => void submit(event)}>
            <fieldset>
                <legend>Save for</legend>
                <label><input type='radio' name='saving-kind' checked={kind === 'item'} onChange={() => setKind('item')} /> Something with a price</label>
                <label><input type='radio' name='saving-kind' checked={kind === 'sum'} onChange={() => setKind('sum')} /> A sum I name myself</label>
            </fieldset>
            <div className='bar'>
                <div className='field'>
                    <label htmlFor='saving-name'>{kind === 'item' ? 'Item' : 'What for'}</label>
                    <input id='saving-name' className='plain' required maxLength={100} list={kind === 'item' ? 'saving-items' : undefined} autoComplete='off' value={name} onChange={event => setName(event.target.value)} />
                    {kind === 'item' && <datalist id='saving-items'>{prices.map(line => <option key={line.id} value={line.name} />)}</datalist>}
                </div>
                {kind === 'item'
                    ? <div className='field'><label htmlFor='saving-count'>How many</label><input id='saving-count' className='plain' type='number' required min='1' max='1000000' step='1' value={count} onChange={event => setCount(event.target.value)} style={{ width: '7rem' }} /></div>
                    : <PriceInput id='saving-sum' label='Sum' amount={amount} unit={unit} onAmount={setAmount} onUnit={setUnit} />}
            </div>
            {kind === 'item' && wanted && <p className='quiet'>{money.format(wanted.divine * Number(count))} at today’s price. The target follows the price.</p>}
            {kind === 'sum' && <p className='quiet'>The sum is kept in Divine Orbs and does not move.</p>}
            <fieldset>
                <legend>What counts as saved</legend>
                <label><input type='radio' name='saving-counts' checked={!some} onChange={() => setSome(false)} /> Everything I count in Worth</label>
                <label><input type='radio' name='saving-counts' checked={some} onChange={() => setSome(true)} /> Only some of it</label>
            </fieldset>
            {some && (
                <fieldset>
                    <legend>These count</legend>
                    {choices.map(line => (
                        <label key={line.id}><input type='checkbox' checked={only.includes(line.id)} onChange={() => setOnly(before => before.includes(line.id) ? before.filter(id => id !== line.id) : [...before, line.id])} /> {line.name}</label>
                    ))}
                </fieldset>
            )}
            <Button type='submit' label='Start saving' />
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};
