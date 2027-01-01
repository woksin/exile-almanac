import { useState } from 'react';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { looksLikeCopy, maximumCopyLength } from '../../Finding/ItemPaste/itemPaste';
import { MyCharacters } from '../../Journal/Characters/Listing/Listing';
import { useMarket } from '../../Market/useMarket';
import { Section } from '../../Ui/Page';
import { useSettled } from '../../Ui/useSettled';
import { ItemNumbersSummary } from '../ItemNumbersSummary';
import { CopiedModifiers, CopiedTrial } from './CopiedGear';
import { CopiedItemActions } from './CopiedItemActions';
import { CopiedPrice } from './CopiedPrice';
import { CopiedWaystone } from './CopiedWaystone';
import { CopiedWishes } from './CopiedWishes';
import { CopiedItemKind } from './CopiedItemKind';
import { LookAtCopiedItem, type CopiedItemAnswer } from './LookingAt';
import { useCopyAnswer } from './useCopyAnswer';
import './itemDialog.css';

const readCopy = () => Object.assign(new LookAtCopiedItem(), { readNotebook: true });
const copyHint = 'Copy an item in the game with Ctrl+C and paste all of its text here.';

const Details = ({ answer, text, onClose }: { answer: CopiedItemAnswer; text: string; onClose: () => void }) => {
    const market = useMarket();
    const [characters] = MyCharacters.use();
    const [chosen, choose] = useState('');
    const names = characters.data?.map(character => character.id) ?? [];
    const character = names.includes(chosen) ? chosen : names[0] ?? '';
    const { item, kind } = answer;
    if (!item) return <p className='quiet' role='status'>This does not look like a copied item. {copyHint}</p>;
    const gear = kind === CopiedItemKind.gear;
    const waystone = kind === CopiedItemKind.waystone;
    const prices = waystone || item.rarity.toLowerCase() === 'rare' ? [] : market.prices.data?.filter(line => line.name.toLowerCase() === item.name.toLowerCase()) ?? [];
    const price = prices.length === 1 ? prices[0] : undefined;
    const about = [item.base, item.rarity, item.class, item.level > 0 && `item level ${item.level}`, item.stack > 1 && `${item.stack} in this stack`].filter(Boolean).join(' · ');
    return (
        <>
            {!waystone && <Section title={item.name} note={about}>
                <ItemNumbersSummary numbers={answer.numbers} />
                {!gear && item.lines.some(line => !line.startsWith('{')) && <ul className='plain-list'>{item.lines.filter(line => !line.startsWith('{')).map((line, index) => <li key={index}>{line}</li>)}</ul>}
                {!gear && !price && (kind !== CopiedItemKind.stack || market.prices.isReady) && <p className='quiet'>
                    {kind === CopiedItemKind.stack ? 'No sampled exchange price is known for this item.' : 'The almanac has nothing more on this kind of item.'}
                </p>}
            </Section>}
            <CopiedItemActions text={text} existing={answer.kept} market={market} character={character} slots={answer.slots} />
            {gear && <>
                <CopiedModifiers text={text} onClose={onClose} />
                {character && <Section title='Compared with what is worn'>
                    <div className='field'><label htmlFor='item-character'>Character</label>
                        <select id='item-character' className='plain' value={character} onChange={event => choose(event.target.value)}>
                            {names.map(name => <option key={name}>{name}</option>)}
                        </select>
                    </div>
                    {answer.slots.map(slot => <CopiedTrial key={`${character}:${slot}`} slot={slot} text={text} character={character} />)}
                </Section>}
                <CopiedWishes text={text} market={market} />
            </>}
            {waystone && <CopiedWaystone text={text} />}
            {price && <CopiedPrice key={price.id} line={price} count={item.stack} market={market} onClose={onClose} />}
        </>
    );
};

const CopyResult = ({ text, onClose }: { text: string; onClose: () => void }) => {
    const result = useCopyAnswer(readCopy, text);
    return !result ? <p role='status' className='quiet'>Reading the copy…</p> : result.answer ?
        <Details answer={result.answer} text={text} onClose={onClose} /> : <p role='alert' className='bad'>{result.message}</p>;
};

const CopyPaste = ({ copy, onClose }: { copy: string; onClose: () => void }) => {
    const [text, setText] = useState(copy);
    const settled = useSettled(text);
    return (
        <>
            <div className='field'>
                <label htmlFor='look-at-copy'>Copied item</label>
                <textarea id='look-at-copy' className='plain' rows={text ? 3 : 5} spellCheck={false} maxLength={maximumCopyLength}
                    value={text} onChange={event => setText(event.target.value)} placeholder={copyHint}
                    onPaste={event => {
                        const next = event.clipboardData.getData('text');
                        if (looksLikeCopy(next)) { event.preventDefault(); setText(next); }
                    }} />
            </div>
            {text.trim() && text === settled && <CopyResult key={text} text={text} onClose={onClose} />}
        </>
    );
};

export const ItemDialog = ({ copy, sequence, onClose }: { copy: string; sequence: number; onClose: () => void }) => (
    <Dialog title='Look at an item' buttons={null} initialFocus={DialogInitialFocus.Content} dismissable width='52rem'
        onClose={onClose} pt={{ backdrop: { className: 'item-backdrop' }, positioner: { className: 'item-positioner' }, root: { className: 'item-dialog' } }}>
        <div className='item-content'><CopyPaste key={sequence} copy={copy} onClose={onClose} /></div>
    </Dialog>
);
