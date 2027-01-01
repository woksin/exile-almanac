import { useEffect, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatAmount, plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { certainTier, useModifierAnswer } from '../../Workbench/Modifiers';
import { formatDamage, ItemNumbersComparison, ItemNumbersSummary } from '../ItemNumbersSummary';
import { damageLabels } from './damageLabels';
import { ComparedLines } from '../ComparedLines';
import { slotLabels, wishedStat } from '../gearLabels';
import { KeepItem } from '../Keeping/Keeping';
import { ItemOrigin } from '../Keeping/ItemOrigin';
import { CheckWantedItem, type WantedItemCheck } from './Checking/Checking';
import type { WantedItem } from './Listing/Listing';
import type { ModifierMatch, WishMatch } from './WishMatch';

const verdict = (match: WishMatch) => {
    if (match.unidentified) return 'Not identified';
    const missed = match.modifiers.filter(line => line.modifier.required && !line.met).length + (match.damage && !match.damage.met ? 1 : 0);
    return match.meets ? 'Meets this wish' : `Misses ${plural(missed, 'must-have')}`;
};

const found = (line: ModifierMatch) => {
    if (!line.line) return 'Missing';
    if (line.shortBy != null && line.shortBy > 0) return `${line.line}, short by ${formatAmount(line.shortBy)}`;
    return line.modifier.minimum != null && line.value == null ? `${line.line}, no number to check` : line.line;
};

export const Match = ({ match, href, children }: { match: WishMatch; href?: string; children?: ReactNode }) => (
    <li className='offer'>
        <h3 className={match.meets ? 'good' : match.unidentified ? 'quiet' : 'bad'}>{verdict(match)}</h3>
        <p>{href ? <a href={href}>{match.name}</a> : match.name}{match.character && ` for ${match.character}`}</p>
        {(match.damage || match.modifiers.length > 0) && <div className='table-scroll'><table className='ledger'>
            <thead><tr><th scope='col'>You want</th><th scope='col'><span className='sr-only'>How much you want it</span></th><th scope='col'>On this item</th></tr></thead>
            <tbody>{match.damage && <tr>
                <td>{damageLabels[match.damage.goal.kind]} damage per second, at least {formatDamage(match.damage.goal.minimum)}</td>
                <td className='quiet'>Must have</td>
                <td className={match.damage.met ? 'good' : 'bad'}>{match.damage.value == null ? 'Not shown on this item' : `${formatDamage(match.damage.value)}${match.damage.met ? '' : `, short by ${formatDamage(match.damage.goal.minimum - match.damage.value)}`}`}</td>
            </tr>}{match.modifiers.map((line, index) => (
                <tr key={index}>
                    <td>{wishedStat(line.modifier.words)}{line.modifier.minimum != null && `, at least ${formatAmount(line.modifier.minimum)}`}</td>
                    <td className='quiet'>{line.modifier.required ? 'Must have' : 'Nice to have'}</td>
                    <td className={line.met ? 'good' : line.modifier.required ? 'bad' : 'quiet'}>{found(line)}</td>
                </tr>
            ))}</tbody>
        </table></div>}
        {children}
    </li>
);

const Results = ({ check }: { check: WantedItemCheck }) => {
    const matches = check.wishes.filter(match => match.rightClass).sort((one, other) => Number(other.meets) - Number(one.meets));
    const others = check.wishes.length - matches.length;
    return (
        <div className='wanted-check'>
            <h3>{check.name}</h3>
            <ItemNumbersSummary explained numbers={check.numbers} />
            {check.unidentified && <p className='quiet'>Identify the item and copy it again to check its modifiers.</p>}
            {check.wishes.length === 0 && <p className='quiet'>There are no open wishes to check. Add one below.</p>}
            {matches.length > 0 && <ul className='plain-list'>{matches.map(match => <Match key={String(match.id)} match={match} href={`#wish-${String(match.id)}`} />)}</ul>}
            {others > 0 && <p className='quiet'>{matches.length === 0 && 'No wish is for this kind of item. '}{plural(others, 'wish', 'wishes')} for other kinds of items not checked.</p>}
            <h3>Compared with what is worn</h3>
            {check.worn.length === 0 && <p className='quiet'>Nothing in a matching slot. Record what you wear on the Gear page to compare.</p>}
            {check.worn.map(worn => <details key={`${worn.character}-${worn.slot}`} open={check.worn.length === 1}><summary>{worn.character}, {slotLabels[worn.slot]}: {worn.item}</summary>
                <ItemNumbersComparison first={worn.item} second={check.name} before={worn.numbers} after={check.numbers} />
                <ComparedLines first={worn.item} second={check.name} lines={worn.lines} />
            </details>)}
        </div>
    );
};

const ModifierTiers = ({ text }: { text: string }) => {
    const answer = useModifierAnswer(text)?.answer;
    if (!answer?.lines.length) return null;
    return <ul className='plain-list'>{answer.lines.map(line => {
        const label = certainTier(answer, line.index);
        return <li key={line.index}>{line.text}{label && <> <small className='quiet'>{label}</small></>}</li>;
    })}</ul>;
};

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
            {result?.check && <><Results check={result.check} /><ModifierTiers text={text} />
                <p><Link to='/modifiers' state={{ text }}>Tiers and open slots</Link></p><Button outlined label='Keep in the notebook' disabled={kept.text === text && kept.success} onClick={() => void save()} /></>}
            {kept.text === text && kept.success && <p className='quiet' role='status'>Added to the notebook.</p>}
            {kept.text === text && kept.message && <p className='bad' role='alert'>{kept.message}</p>}
        </Section>
    );
};
