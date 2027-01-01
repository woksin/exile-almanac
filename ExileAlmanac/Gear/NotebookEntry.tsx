import { useState } from 'react';
import { Link } from 'react-router-dom';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button } from '@cratis/components/Common';
import type { Money } from '../Market/units';
import { failure } from '../Ui/failure';
import { formatDateTime } from '../Ui/format';
import { ModifiersFromItem } from '../Workbench/Modifiers';
import { type ChosenOrigin, notSaid, originValues } from './chosenOrigin';
import { CorrectItemOrigin } from './Correcting/Correcting';
import { DiscardItem } from './Discarding/Discarding';
import { placeLabels, slotLabels } from './gearLabels';
import { ItemNumbersSummary } from './ItemNumbersSummary';
import { ItemLineList } from './ItemLineList';
import { ItemOrigin } from './Keeping/ItemOrigin';
import { ItemMomentKind } from './Notebook/ItemMomentKind';
import type { ItemLine } from './Reading/ItemReading';
import type { ItemMoment, KeptItem } from './Notebook/Notebook';
import { NoteItem } from './Noting/Noting';
import { OriginFields } from './OriginFields';
import { WearForm } from './WearForm';

const cameFrom = (item: KeptItem, money: Money) => {
    switch (item.origin) {
        case ItemOrigin.dropped: return 'Dropped';
        case ItemOrigin.crafted: return 'Crafted';
        case ItemOrigin.bought: return item.paidDivine > 0 ? `Bought for ${money.format(item.paidDivine)}` : 'Bought';
        case ItemOrigin.reward: return 'A reward';
        default: return 'Added to the notebook';
    }
};

const describe = (moment: ItemMoment, item: KeptItem, money: Money) => {
    const where = `${moment.character}, ${(slotLabels[moment.slot] ?? '').toLowerCase()}`;
    switch (moment.kind) {
        case ItemMomentKind.kept: return cameFrom(item, money);
        case ItemMomentKind.putOn: return `Put on by ${where}${moment.other ? `, in place of ${moment.other}` : ''}`;
        case ItemMomentKind.replaced: return `Replaced by ${moment.other} (${where})`;
        case ItemMomentKind.takenOff: return `Taken off by ${where}`;
        case ItemMomentKind.offered: return `Offered for ${money.format(moment.divine)}`;
        case ItemMomentKind.sold: return `Sold for ${money.format(moment.divine)}`;
        case ItemMomentKind.withdrawn: return 'Withdrawn from sale';
        case ItemMomentKind.baseOfCraft: return `Used as the base of a craft: ${moment.other}`;
        case ItemMomentKind.craftFinished: return `Craft finished: ${moment.other}, cost ${money.format(moment.divine)}`;
        default: return '';
    }
};

const ReadNotebookLines = ({ itemId, lines }: { itemId: string; lines: ItemLine[] }) => {
    const [result] = ModifiersFromItem.use({ itemId });
    return <ItemLineList lines={lines} answer={result.isReady && result.isSuccess ? result.data?.item : undefined} />;
};

interface NotebookEntryProps { league: string; item: KeptItem; money: Money; characters: string[]; picked: boolean; onPick: () => void }

export const NotebookEntry = ({ league, item, money, characters, picked, onPick }: NotebookEntryProps) => {
    const [open, setOpen] = useState<'wear' | 'note' | 'origin'>();
    const [reading, setReading] = useState(false);
    const [note, setNote] = useState('');
    const [chosen, setChosen] = useState<ChosenOrigin>(notSaid);
    const [message, setMessage] = useState('');
    const [write] = NoteItem.use();
    const [correct] = CorrectItemOrigin.use();
    const [discard] = DiscardItem.use();
    const [confirm] = useConfirmationDialog('Remove this item?', `${item.item.name} is taken out of the notebook. Use this for an item you added by mistake.`, DialogButtons.YesNo);
    const id = String(item.id);
    const toggle = (what: 'wear' | 'note' | 'origin') => {
        const unit = item.paidDivine >= 1 ? 'divine' : 'exalted';
        setChosen({ origin: item.origin, craft: item.craft, unit, amount: item.paidDivine > 0 ? String(Number(money.inUnit(item.paidDivine, unit).toPrecision(4))) : '' });
        setNote(item.note);
        setMessage('');
        setOpen(open === what ? undefined : what);
    };
    const save = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(write, { itemId: item.id, note }).execute();
        setMessage(failure(result));
        if (result.isSuccess) setOpen(undefined);
    };
    const saveOrigin = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(correct, { itemId: item.id, ...originValues(chosen, money) }).execute();
        setMessage(failure(result));
        if (result.isSuccess) setOpen(undefined);
    };
    const remove = async () => {
        if (await confirm() !== DialogResult.Yes) return;
        setMessage(failure(await Object.assign(discard, { itemId: item.id }).execute()));
    };
    const worn = item.life.some(moment => moment.kind === ItemMomentKind.putOn);
    return (
        <li className='offer' id={`item-${id}`}>
            <div className='offer-line'>
                <div>
                    <h3>{item.item.name}</h3>
                    <p className='quiet'>{[item.item.base, item.item.rarity, item.item.level > 0 && `item level ${item.item.level}`].filter(Boolean).join(', ')}</p>
                    {item.slots.length === 0 && <p className='quiet'>{item.item.class || 'Other'}: no slot on the Gear page.</p>}
                </div>
                <div>
                    <p>{placeLabels[item.place]}. {cameFrom(item, money)}, {formatDateTime(item.keptAt)}.</p>
                    {item.note && <p className='quiet'>{item.note}</p>}
                    {item.matchesWishes?.map(wish => <p className='quiet' key={String(wish.id)}>Meets <Link to={`/wanted?wish=${String(wish.id)}`}>{wish.name}</Link>.</p>)}
                </div>
                <div className='page-actions'>
                    <label><input type='checkbox' checked={picked} onChange={onPick} aria-label={`Compare ${item.item.name}`} /> Compare</label>
                    {item.slots.length > 0 && <Button outlined size='small' label='Wear' aria-expanded={open === 'wear'} onClick={() => toggle('wear')} />}
                    <Link to={`/wanted?from=${id}`}>Wish from this item</Link>
                    <Button outlined size='small' label='Note' aria-expanded={open === 'note'} onClick={() => toggle('note')} />
                    <Button outlined size='small' label='Origin' aria-expanded={open === 'origin'} onClick={() => toggle('origin')} />
                    {!worn && <Button outlined size='small' label='Remove' onClick={() => void remove()} />}
                </div>
            </div>
            <ItemNumbersSummary numbers={item.numbers} />
            {open === 'wear' && (characters.length > 0
                ? <WearForm itemId={item.id} characters={characters} slots={item.slots} onDone={() => setOpen(undefined)} />
                : <p className='quiet'>First say which character is yours on the <Link to='/log'>Game log</Link> page.</p>)}
            {open === 'origin' && (
                <form className='bar' onSubmit={event => void saveOrigin(event)}>
                    <OriginFields id={`change-${id}`} league={league} chosen={chosen} onChange={setChosen} />
                    <Button type='submit' label='Save' />
                </form>
            )}
            {open === 'note' && (
                <form className='bar' onSubmit={event => void save(event)}>
                    <div className='field' style={{ flex: '1 1 16rem' }}><label htmlFor={`note-${id}`}>Note</label><input id={`note-${id}`} className='plain' maxLength={500} value={note} onChange={event => setNote(event.target.value)} /></div>
                    <Button type='submit' label='Save' />
                </form>
            )}
            {message && <p role='alert' className='bad'>{message}</p>}
            <details onToggle={event => setReading(event.currentTarget.open)}>
                <summary>Everything on it, and what happened to it</summary>
                <div className='columns'>
                    <div>
                        {reading ? <ReadNotebookLines itemId={id} lines={item.lines} /> : <ItemLineList lines={item.lines} />}
                        <Link to={`/modifiers?from=${id}`}>Tiers and open slots</Link>
                    </div>
                    <ul className='facts'>{item.life.map((moment, index) => <li key={index}>{formatDateTime(moment.at)}: {describe(moment, item, money)}</li>)}</ul>
                </div>
            </details>
        </li>
    );
};
