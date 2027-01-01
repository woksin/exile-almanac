import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button, NumericInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { DamageKind } from './DamageKind';
import { damageLabels } from './damageLabels';
import { ChangeWantedItem } from './Changing/Changing';
import type { WantedItem } from './Listing/Listing';
import type { WishStarter } from './Starting/Starting';
import { WantItem } from './Wanting/Wanting';

interface DraftLine { key: string; words: string; minimum: string; required: boolean }
interface WishDraft { name: string; itemClass: string; modifiers: { words: string; minimum?: number | null; required: boolean }[] }
interface WishFormProps { wish?: WantedItem; draft?: WishDraft; starter?: WishStarter; itemClass?: string; character?: string; characters: string[]; money: Money; canConvert: (unit: RealUnit) => boolean; onDone: () => void }

const damageOptions = [DamageKind.total, DamageKind.physical, DamageKind.elemental].map(value => ({ value, label: damageLabels[value] }));

const newLine = (words = '', minimum = '', required = true): DraftLine => ({ key: String(Guid.create()), words, minimum, required });

export const WishForm = ({ wish, draft, starter, itemClass: preferredClass = '', character = '', characters, money, canConvert, onDone }: WishFormProps) => {
    const details = wish?.details;
    const [name, setName] = useState(details?.name ?? draft?.name ?? (starter ? `Upgrade for ${starter.name}`.slice(0, 80) : ''));
    const [itemClass, setItemClass] = useState(details?.itemClass ?? draft?.itemClass ?? starter?.itemClass ?? preferredClass);
    const [owner, setOwner] = useState(details?.character ?? character);
    const [damageKind, setDamageKind] = useState(details?.damage?.kind ?? DamageKind.total);
    const [damageMinimum, setDamageMinimum] = useState(details?.damage?.minimum);
    const [reason, setReason] = useState(details?.reason ?? '');
    const [tradeSearch, setTradeSearch] = useState(details?.tradeSearch ?? '');
    const [amount, setAmount] = useState(details?.budgetDivine == null ? '' : String(details.budgetDivine));
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [modifiers, setModifiers] = useState(() => (details?.modifiers ?? draft?.modifiers)?.map(line => newLine(line.words, String(line.minimum ?? ''), line.required)) ?? []);
    const [save] = WantItem.use();
    const [change] = ChangeWantedItem.use();
    const [message, setMessage] = useState('');
    const update = (key: string, fields: Partial<DraftLine>) => setModifiers(current => current.map(line => line.key === key ? { ...line, ...fields } : line));
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        if (amount !== '' && !canConvert(unit)) { setMessage('There is no rate for this currency yet. Enter the maximum in Divine Orbs.'); return; }
        const values = { name, itemClass, character: owner, reason, tradeSearch: tradeSearch.trim() || undefined, budgetDivine: amount === '' ? undefined : money.toDivine(Number(amount), unit),
            damage: damageMinimum === undefined ? undefined : { kind: damageKind, minimum: damageMinimum },
            modifiers: modifiers.map(line => ({ words: line.words, minimum: line.minimum === '' ? undefined : Number(line.minimum), required: line.required })) };
        const result = wish
            ? await Object.assign(change, { wishId: wish.id, details: values }).execute()
            : await Object.assign(save, { wishId: Guid.create(), details: values }).execute();
        setMessage(failure(result));
        if (result.isSuccess) onDone();
    };
    return (
        <form onSubmit={event => void submit(event)}>
            <div className='bar'>
                <div className='field'><label htmlFor='wish-name'>Wish name</label><input id='wish-name' className='plain' value={name} required maxLength={80} onChange={event => setName(event.target.value)} /></div>
                <div className='field'><label htmlFor='wish-class'>Item class (as copied)</label><input id='wish-class' className='plain' value={itemClass} required maxLength={80} placeholder='Rings' onChange={event => setItemClass(event.target.value)} /></div>
                <div className='field'><label htmlFor='wish-character'>Character (optional)</label><select id='wish-character' className='plain' value={owner} onChange={event => setOwner(event.target.value)}><option value=''>Any character</option>{[...new Set([...characters, ...(owner ? [owner] : [])])].map(one => <option key={one}>{one}</option>)}</select></div>
            </div>
            <fieldset>
                <legend>Weapon damage (optional)</legend>
                <div className='bar'>
                    <div className='field'><label htmlFor='wish-damage-kind'>Damage type</label><Dropdown id='wish-damage-kind' options={damageOptions} value={damageKind} onChange={setDamageKind} /></div>
                    <div className='field'><label htmlFor='wish-damage'>Minimum damage per second</label><NumericInput id='wish-damage' className='plain' min={0} step='any' value={damageMinimum} onChange={setDamageMinimum} /></div>
                </div>
            </fieldset>
            {!!starter?.lines.length && (
                <fieldset>
                    <legend>Lines from {starter.name}</legend>
                    <p className='quiet'>Pick a line to use its current number. Then change the minimum below.</p>
                    <ul className='plain-list'>{starter.lines.map((line, index) => <li key={index}><Button text type='button' label={`Use ${line.text}`} disabled={modifiers.some(modifier => modifier.words === line.pattern)} onClick={() => setModifiers(current => [...current, newLine(line.pattern, String(line.value ?? ''))])} /></li>)}</ul>
                </fieldset>
            )}
            <fieldset>
                <legend>Modifiers</legend>
                <p className='quiet'>Use words from a copied line. Use # in place of a number; the minimum applies to the first number.</p>
                {modifiers.map((line, index) => (
                    <div className='bar' key={line.key}>
                        <div className='field'><label htmlFor={`words-${line.key}`}>Words for modifier {index + 1}</label><input id={`words-${line.key}`} className='plain' required maxLength={200} value={line.words} onChange={event => update(line.key, { words: event.target.value })} /></div>
                        <div className='field'><label htmlFor={`minimum-${line.key}`}>Minimum (optional)</label><input id={`minimum-${line.key}`} className='plain' type='number' step='any' value={line.minimum} onChange={event => update(line.key, { minimum: event.target.value })} style={{ width: '8rem' }} /></div>
                        <div className='field'><label htmlFor={`priority-${line.key}`}>Priority</label><select id={`priority-${line.key}`} className='plain' value={line.required ? 'required' : 'nice'} onChange={event => update(line.key, { required: event.target.value === 'required' })}><option value='required'>Must have</option><option value='nice'>Nice to have</option></select></div>
                        <Button text type='button' label='Remove' aria-label={`Remove modifier ${index + 1}`} onClick={() => setModifiers(current => current.filter(one => one.key !== line.key))} />
                    </div>
                ))}
                <Button outlined type='button' label='Add a modifier' onClick={() => setModifiers(current => [...current, newLine()])} />
            </fieldset>
            <div className='bar'>
                <PriceInput id='wish-budget' label='Most I would pay (optional)' amount={amount} unit={unit} optional onAmount={setAmount} onUnit={setUnit} />
                <div className='field' style={{ flex: '1 1 14rem' }}><label htmlFor='wish-reason'>Why (optional)</label><input id='wish-reason' className='plain' value={reason} maxLength={500} onChange={event => setReason(event.target.value)} /></div>
            </div>
            <div className='field'>
                <label htmlFor='wish-trade'>Trade search (optional)</label>
                <input id='wish-trade' className='plain' type='url' value={tradeSearch} maxLength={2000} placeholder='https://www.pathofexile.com/trade2/search/…' aria-describedby='wish-trade-help' onChange={event => setTradeSearch(event.target.value)} />
                <p id='wish-trade-help' className='quiet'>Make the search on the trade site and paste its address here. The almanac only opens it; it never looks up listings.</p>
            </div>
            <div className='page-actions'><Button type='submit' label={wish ? 'Save changes' : 'Save wish'} /><Button text type='button' label='Cancel' onClick={onDone} /></div>
            {message && <p className='bad' role='alert'>{message}</p>}
        </form>
    );
};
