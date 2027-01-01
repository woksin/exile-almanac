import { useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { useMarket } from '../Market/useMarket';
import { failure } from '../Ui/failure';
import { Section } from '../Ui/Page';
import { notSaid } from './chosenOrigin';
import { ItemNumbersComparison, ItemNumbersSummary } from './ItemNumbersSummary';
import { ComparedLines } from './ComparedLines';
import { allSlots, formatChange, formatStat, slotLabels, statLabels } from './gearLabels';
import { GearSlot } from './GearSlot';
import { keepCopiedItem } from './keepCopiedItem';
import { KeepItem } from './Keeping/Keeping';
import { LookAtCopiedItem } from './LookingAt/LookingAt';
import { OriginFields } from './OriginFields';
import { PutOnItem } from './PuttingOn/PuttingOn';
import { Gap } from './ResistanceTable';
import { type GearTrial, TryItem } from './Trying/Trying';
import { usePastedText } from './usePastedText';

export const TrialOutcome = ({ trial }: { trial: GearTrial }) => (
    <>
        <h3>{trial.item}{trial.replaces ? ` in place of ${trial.replaces}` : ' in an empty slot'}</h3>
        {trial.replaces
            ? <ItemNumbersComparison first={trial.replaces} second={trial.item} before={trial.wornNumbers} after={trial.pastedNumbers} />
            : <ItemNumbersSummary explained numbers={trial.pastedNumbers} />}
        {trial.resistances.filter(change => change.fallsBelowMaximum).map(change => (
            <p key={change.after.element} className='bad'>{statLabels[change.after.element]} falls below the maximum: {formatStat(change.after.element, change.after.missing!)} short.</p>
        ))}
        {trial.stats.length === 0 ? <p>None of the totals change.</p> : (
            <div className='table-scroll'><table className='ledger'>
                <thead><tr><th>From gear</th><th className='r'>Now</th><th className='r'>With it</th><th className='r'>Change</th></tr></thead>
                <tbody>{trial.stats.map(change => (
                    <tr key={change.stat}><td>{statLabels[change.stat]}</td><td className='r'>{formatStat(change.stat, change.before)}</td><td className='r'>{formatStat(change.stat, change.after)}</td><td className={`r ${change.after > change.before ? 'good' : 'bad'}`}>{formatChange(change.stat, change.after - change.before)}</td></tr>
                ))}</tbody>
            </table></div>
        )}
        <div className='table-scroll' style={{ marginTop: '1rem' }}><table className='ledger'>
            <thead><tr><th>Against the maximum</th><th className='r'>Now</th><th className='r'>With it</th></tr></thead>
            <tbody>{trial.resistances.map(change => <tr key={change.after.element}><td>{statLabels[change.after.element]}</td><td className='r'><Gap total={change.before} /></td><td className='r'><Gap total={change.after} /></td></tr>)}</tbody>
        </table></div>
        {trial.spare.length > 0 && (
            <>
                <h3 style={{ marginTop: '1rem' }}>Other pieces with resistance to spare</h3>
                <p className='quiet'>Each amount could go on its own, not all of them together.</p>
                <ul className='facts'>{trial.spare.map(spare => <li key={`${spare.slot}:${spare.element}`}>{spare.item} ({slotLabels[spare.slot].toLowerCase()}): {formatStat(spare.element, spare.spare)} of its {formatStat(spare.element, spare.gives)} {statLabels[spare.element].toLowerCase()}</li>)}</ul>
            </>
        )}
        {trial.replaces && <details style={{ marginTop: '1rem' }}><summary>The two items side by side</summary><ComparedLines first={trial.replaces} second={trial.item} lines={trial.lines} /></details>}
    </>
);

const Trial = ({ character, slot, text, onWorn }: { character: string; slot: GearSlot; text: string; onWorn: () => void }) => {
    const { league, money } = useMarket();
    const [chosen, setChosen] = useState(notSaid);
    const [result] = TryItem.use({ character, slot, text });
    const [keep] = KeepItem.use();
    const [putOn] = PutOnItem.use();
    // An item that was kept but could not be put on must not be kept again on the next try.
    const [kept, setKept] = useState<Guid>();
    const [message, setMessage] = useState('');
    const wear = async () => {
        let itemId = kept;
        if (!itemId) {
            const added = await keepCopiedItem(keep, text, league, chosen, money);
            if (!added.result.isSuccess) { setMessage(failure(added.result)); return; }
            itemId = added.itemId;
            setKept(itemId);
        }
        const worn = await Object.assign(putOn, { itemId, character, slot, since: undefined }).execute();
        setMessage(failure(worn));
        if (worn.isSuccess) onWorn();
    };
    const trial = result.data?.stats ? result.data : undefined;
    if (!trial) return <p className='quiet' role='status'>Loading…</p>;
    if (trial.problem) return <p role='alert' className='bad'>{trial.problem}</p>;
    return (
        <>
            <TrialOutcome trial={trial} />
            {trial.resistances.some(change => change.fallsBelowMaximum) && <p><Link to={`/gear/mix?character=${encodeURIComponent(character)}`}>See if a mix reaches it</Link>. Keep the copied piece in the notebook first to include it.</p>}
            <p><Link to='/modifiers' state={{ text }}>Tiers and open slots</Link></p>
            <div className='bar' style={{ marginTop: '1rem' }}>
                {!kept && <OriginFields id='try' league={league} chosen={chosen} onChange={setChosen} />}
                <Button label='I wear this now' onClick={() => void wear()} />
            </div>
            <p className='quiet'>This also keeps it in the notebook.</p>
            {message && <p role='alert' className='bad'>{message}</p>}
        </>
    );
};

export const TrySection = ({ character, wornSlots }: { character: string; wornSlots: GearSlot[] }) => {
    const [slot, setSlot] = useState(GearSlot.helmet);
    const [text, setText] = useState('');
    const [message, setMessage] = useState('');
    const controls = useRef<HTMLDivElement>(null);
    const lastPaste = useRef(0);
    const lastPick = useRef(0);
    const show = () => controls.current?.closest('section')?.scrollIntoView({ block: 'start' });
    const refuse = () => {
        lastPaste.current += 1;
        setMessage('This is not a copied item. In the game, point at the item, press Ctrl+C, and paste it here.');
        show();
    };
    const take = async (pasted: string) => {
        const paste = ++lastPaste.current;
        const choice = lastPick.current;
        setMessage('');
        show();
        const result = await Object.assign(new LookAtCopiedItem(), { text: pasted, readNotebook: false }).execute().catch(() => undefined);
        if (paste !== lastPaste.current) return;
        if (!result?.isSuccess || !result.response) {
            setMessage((result && failure(result)) || 'This item could not be checked. Try pasting it again.');
            return;
        }
        const { slots } = result.response;
        if (choice === lastPick.current && slots.length > 0) {
            const preferred = slots.includes(GearSlot.mainHand) ? GearSlot.mainHand : slots.find(slot => wornSlots.includes(slot)) ?? slots[0];
            setSlot(current => slots.includes(current) ? current : preferred);
        }
        setText(pasted);
    };
    usePastedText(pasted => void take(pasted), refuse);
    return (
        <Section title='Would this be better?' note='Nothing is saved until you say you wear it.'>
            <div className='bar' ref={controls}>
                <div className='field'><label htmlFor='try-slot'>Slot</label><select id='try-slot' className='plain' value={slot} onChange={event => { lastPick.current += 1; setSlot(Number(event.target.value)); }}>{allSlots.map(one => <option key={one} value={one}>{slotLabels[one]}</option>)}</select></div>
                {text && <Button outlined label='Clear' onClick={() => { lastPaste.current += 1; setText(''); }} />}
            </div>
            {message && <p role='alert' className='bad'>{message}</p>}
            {text
                ? <Trial key={`${character}:${slot}:${text}`} character={character} slot={slot} text={text} onWorn={() => setText('')} />
                : <p className='quiet'>Copy an item in the game with Ctrl+C and paste it outside a field. You can change the slot afterwards.</p>}
        </Section>
    );
};
