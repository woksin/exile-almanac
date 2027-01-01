import { useEffect, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatAmount } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { formatDamage, ItemNumbersComparison, ItemNumbersSummary } from '../ItemNumbersSummary';
import { damageLabels } from './damageLabels';
import { ComparedLines } from '../ComparedLines';
import { slotLabels } from '../gearLabels';
import { KeepItem } from '../Keeping/Keeping';
import { ItemOrigin } from '../Keeping/ItemOrigin';
import { CheckWantedItem, type WantedItemCheck } from './Checking/Checking';
import type { WantedItem } from './Listing/Listing';

const Results = ({ check }: { check: WantedItemCheck }) => (
    <>
        <h3>{check.name}</h3>
        <ItemNumbersSummary numbers={check.numbers} />
        {check.unidentified && <p className='quiet'>Identify the item and copy it again to check its modifiers.</p>}
        {check.wishes.length === 0 && <p className='quiet'>There are no open wishes to check. Add one below.</p>}
        <ul className='plain-list'>{check.wishes.map(match => (
            <li key={String(match.id)} className='offer'>
                <a href={`#wish-${String(match.id)}`}>{match.name}</a>{match.character && ` for ${match.character}`}: {match.meets ? 'Meets this wish' : !match.rightClass ? `Different item class (wanted ${match.itemClass})` : match.unidentified ? 'Not identified' : 'Does not meet this wish'}.
                {match.damage && <p>At least {formatDamage(match.damage.goal.minimum)} {damageLabels[match.damage.goal.kind].toLowerCase()} damage per second: {match.damage.value == null
                    ? 'not shown on this item' : match.damage.met ? 'met' : `short by ${formatDamage(match.damage.goal.minimum - match.damage.value)}`}.</p>}
                {match.modifiers.length > 0 && <ul>{match.modifiers.map((line, index) => (
                    <li key={index}>{line.modifier.required ? 'Must have' : 'Nice to have'}: {line.modifier.words}{line.modifier.minimum != null && `, at least ${formatAmount(line.modifier.minimum)}`}.
                        {' '}{!line.line ? 'Missing' : line.shortBy != null && line.shortBy > 0 ? `${line.line} (short by ${formatAmount(line.shortBy)})` : line.modifier.minimum != null && line.value == null ? `${line.line} (no number to check)` : line.line}</li>
                ))}</ul>}
            </li>
        ))}</ul>
        <h3>Compared with what is worn</h3>
        {check.worn.length === 0 && <p className='quiet'>Nothing in a matching slot. Record what you wear on the Gear page to compare.</p>}
        {check.worn.map(worn => <details key={`${worn.character}-${worn.slot}`}><summary>{worn.character}, {slotLabels[worn.slot]}: {worn.item}</summary>
            <ItemNumbersComparison first={worn.item} second={check.name} before={worn.numbers} after={check.numbers} />
            <ComparedLines first={worn.item} second={check.name} lines={worn.lines} />
        </details>)}
    </>
);

export const CheckSection = ({ league, wishes, text, onText }: { league: string; wishes: WantedItem[]; text: string; onText: (text: string) => void }) => {
    const [answer, setAnswer] = useState<{ text: string; check?: WantedItemCheck; message: string }>();
    const [kept, setKept] = useState({ text: '', message: '', success: false });
    const [check] = CheckWantedItem.use();
    const [keep] = KeepItem.use();
    useEffect(() => {
        if (!text.trim()) return;
        let current = true;
        const timer = setTimeout(() => void Object.assign(check, { text }).execute().then(result => {
            if (current) setAnswer({ text, check: result.isSuccess ? result.response : undefined, message: failure(result) });
        }), 200);
        return () => { current = false; clearTimeout(timer); };
    }, [check, text, wishes]);

    const result = answer?.text === text && text.trim() ? answer : undefined;
    const save = async () => {
        const response = await Object.assign(keep, { itemId: Guid.create(), text, league, origin: ItemOrigin.unknown, paidDivine: 0, note: '', craft: '' }).execute();
        setKept({ text, message: failure(response), success: response.isSuccess });
    };
    return (
        <Section title='Check an item' note='This does not record anything. The check uses visible properties and modifiers, not prices.'>
            <div className='field'><label htmlFor='wanted-copy'>Copy an item with Ctrl+C in the game, then paste it here.</label><textarea id='wanted-copy' className='plain' rows={4} spellCheck={false} value={text} onChange={event => onText(event.target.value)} /></div>
            {text.trim() && !result && <p className='quiet' role='status'>Checking…</p>}
            {result?.message && <p className='bad' role='alert'>{result.message}</p>}
            {result?.check && <><Results check={result.check} /><Button outlined label='Keep in the notebook' disabled={kept.text === text && kept.success} onClick={() => void save()} /></>}
            {kept.text === text && kept.success && <p className='quiet' role='status'>Added to the notebook.</p>}
            {kept.text === text && kept.message && <p className='bad' role='alert'>{kept.message}</p>}
        </Section>
    );
};
