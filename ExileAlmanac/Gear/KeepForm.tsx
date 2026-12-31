import { useCallback, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import type { Money } from '../Market/units';
import { failure } from '../Ui/failure';
import { plural } from '../Ui/format';
import { notSaid, originValues } from './chosenOrigin';
import { ItemOrigin } from './Keeping/ItemOrigin';
import { KeepItem } from './Keeping/Keeping';
import { OriginFields } from './OriginFields';
import { usePastedText } from './usePastedText';

/** Keeps whatever is pasted, with where it came from as chosen beforehand. */
export const KeepForm = ({ league, money }: { league: string; money: Money }) => {
    const [chosen, setChosen] = useState(notSaid);
    const [note, setNote] = useState('');
    const [message, setMessage] = useState('');
    const [command] = KeepItem.use();

    const keep = useCallback(async (text: string) => {
        const parts = text.split(/(?=^Item Class:)/m).filter(part => part.startsWith('Item Class:'));
        const items = parts.length > 0 ? parts : [text];
        if (items.length > 1 && chosen.origin === ItemOrigin.bought) { setMessage('Paste bought items one at a time, so each gets its own price.'); return; }
        for (const [index, item] of items.entries()) {
            const result = await Object.assign(command, { itemId: Guid.create(), text: item, league, note, ...originValues(chosen, money) }).execute();
            if (!result.isSuccess) { setMessage(`${index > 0 ? `${plural(index, 'item')} added, then: ` : ''}${failure(result)}`); return; }
        }
        setMessage(items.length === 1 ? 'Added to the notebook.' : `${plural(items.length, 'item')} added to the notebook.`);
        setChosen(notSaid);
        setNote('');
    }, [chosen, command, league, money, note]);
    const refuse = useCallback(() => setMessage('This is not a copied item. In the game, point at the item, press Ctrl+C, and paste it here.'), []);
    usePastedText(text => void keep(text), refuse);

    return (
        <>
            <div className='bar'>
                <OriginFields id='keep' league={league} chosen={chosen} onChange={setChosen} />
                <div className='field' style={{ flex: '1 1 14rem' }}><label htmlFor='keep-note'>Note (optional)</label><input id='keep-note' className='plain' maxLength={500} value={note} onChange={event => setNote(event.target.value)} /></div>
            </div>
            <p className='quiet' role='status'>{message || 'Fill this in first if you like. Then point at an item in the game, press Ctrl+C, or Ctrl+Alt+C for tiers, and paste it anywhere on this page.'}</p>
        </>
    );
};
