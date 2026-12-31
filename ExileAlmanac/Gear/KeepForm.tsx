import { useCallback, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import type { Money } from '../Market/units';
import { failure } from '../Ui/failure';
import { plural } from '../Ui/format';
import { PriceInput, type RealUnit } from '../Ui/PriceInput';
import { CraftState } from '../Workbench/Crafts/Listing/CraftState';
import { CraftsInLeague } from '../Workbench/Crafts/Listing/Listing';
import { ItemOrigin } from './Keeping/ItemOrigin';
import { KeepItem } from './Keeping/Keeping';
import { usePastedText } from './usePastedText';

/** Keeps whatever is pasted, with where it came from as chosen beforehand. */
export const KeepForm = ({ league, money }: { league: string; money: Money }) => {
    const [origin, setOrigin] = useState(ItemOrigin.unknown);
    const [craft, setCraft] = useState('');
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('exalted');
    const [note, setNote] = useState('');
    const [message, setMessage] = useState('');
    const [crafts] = CraftsInLeague.use({ league });
    const [command] = KeepItem.use();

    const keep = useCallback(async (text: string) => {
        const parts = text.split(/(?=^Item Class:)/m).filter(part => part.startsWith('Item Class:'));
        const items = parts.length > 0 ? parts : [text];
        if (items.length > 1 && origin === ItemOrigin.bought) { setMessage('Paste bought items one at a time, so each gets its own price.'); return; }
        for (const [index, item] of items.entries()) {
            const result = await Object.assign(command, {
                itemId: Guid.create(), text: item, origin, league, note, craft: origin === ItemOrigin.crafted ? craft : '',
                paidDivine: origin === ItemOrigin.bought ? money.toDivine(Number(amount || 0), unit) : 0
            }).execute();
            if (!result.isSuccess) { setMessage(`${index > 0 ? `${plural(index, 'item')} added, then: ` : ''}${failure(result)}`); return; }
        }
        setMessage(items.length === 1 ? 'Added to the notebook.' : `${plural(items.length, 'item')} added to the notebook.`);
        setOrigin(ItemOrigin.unknown);
        setCraft('');
        setAmount('');
        setNote('');
    }, [amount, command, craft, league, money, note, origin, unit]);
    const refuse = useCallback(() => setMessage('This is not a copied item. In the game, point at the item, press Ctrl+C, and paste it here.'), []);
    usePastedText(text => void keep(text), refuse);

    return (
        <>
            <div className='bar'>
                <div className='field'>
                    <label htmlFor='keep-origin'>Where it came from</label>
                    <select id='keep-origin' className='plain' value={origin} onChange={event => setOrigin(Number(event.target.value))}>
                        <option value={ItemOrigin.unknown}>Not said</option><option value={ItemOrigin.dropped}>Dropped</option><option value={ItemOrigin.crafted}>Crafted</option>
                        <option value={ItemOrigin.bought}>Bought</option><option value={ItemOrigin.reward}>A reward</option>
                    </select>
                </div>
                {origin === ItemOrigin.bought && <PriceInput id='keep-price' label='What you paid' amount={amount} unit={unit} optional onAmount={setAmount} onUnit={setUnit} />}
                {origin === ItemOrigin.crafted && (
                    <div className='field'>
                        <label htmlFor='keep-craft'>From which craft (optional)</label>
                        <select id='keep-craft' className='plain' value={craft} onChange={event => setCraft(event.target.value)}>
                            <option value=''>Not one of these</option>
                            {(crafts.data ?? []).map(one => <option key={String(one.id)} value={String(one.id)}>{one.goal}{one.state === CraftState.underway ? ' (underway)' : ''}</option>)}
                        </select>
                    </div>
                )}
                <div className='field' style={{ flex: '1 1 14rem' }}><label htmlFor='keep-note'>Note (optional)</label><input id='keep-note' className='plain' maxLength={500} value={note} onChange={event => setNote(event.target.value)} /></div>
            </div>
            <p className='quiet' role='status'>{message || 'Fill this in first if you like. Then point at an item in the game, press Ctrl+C, or Ctrl+Alt+C for tiers, and paste it anywhere on this page.'}</p>
        </>
    );
};
