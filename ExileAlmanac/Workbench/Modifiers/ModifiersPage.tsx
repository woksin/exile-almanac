import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { useLocation, useSearchParams } from 'react-router-dom';
import { Page, Section } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { Equipment, ModifiersFromItem } from './ModifierQueries';
import type { ItemAffix, ModifierAnswer, ModifierSlots } from './Modifiers';
import { ModifierPoolView } from './ModifierPoolView';
import { tierLabel } from './tierLabel';
import { useModifierAnswer } from './useModifierAnswer';

const guidance: Record<string, string> = {
    notCopied: 'Copy an item in the game and paste all of its text here.',
    otherDomain: 'This catalog does not cover jewels or waystones.',
    notRareOrMagic: 'There are no magic or rare modifiers to read on this item. You can look up its base below.',
    unidentified: 'Identify the item in the game, then copy it again.',
    unknownBase: 'This base could not be matched to the equipment catalog. Any tiers shown came from the copy.',
    unexplained: 'The catalog cannot explain all these lines together. Copy with Ctrl+Alt+C to see which lines belong together.',
    partial: 'Some copied modifiers are not in the ordinary roll pool. The game’s copied tiers take precedence.',
    searchLimit: 'There were too many possibilities to check. Copy with Ctrl+Alt+C to see the game’s tiers.',
    inferred: 'This is the only explanation found in the ordinary roll pool. Ctrl+Alt+C shows the game’s own tiers.',
    noItemLevel: 'The copy has no item level. Copy it again to check what tiers can roll.',
    ambiguous: 'More than one combination fits this copy. Ctrl+Alt+C shows which modifiers are really there.'
};

const room = (least: number, most: number, side: string) => most === 0 ? `No room for another ${side}.` :
    `Room for ${least === most ? most : `${least} to ${most}`} more ${side}${most === 1 ? '' : 'es'}.`;

export const OpenSlots = ({ slots }: { slots: ModifierSlots }) => slots.lockedBy ? <p>No room to add modifiers because this item is {slots.lockedBy}.</p> : (
    <p>{room(slots.leastPrefixes, slots.mostPrefixes, 'prefix')} {room(slots.leastSuffixes, slots.mostSuffixes, 'suffix')}</p>
);

const Affixes = ({ affixes, answer }: { affixes: ItemAffix[]; answer: ModifierAnswer }) => affixes.length === 0 ? <p className='quiet'>No other modifier.</p> : (
    <div className='offers'>{affixes.map((affix, index) => (
        <div className='offer' key={index}>
            <h4>{affix.name || (affix.side === 'prefix' ? 'Prefix' : 'Suffix')}</h4>
            <p className='quiet'>{affix.side === 'prefix' ? 'Prefix' : 'Suffix'}{affix.bestTier > 0 && ` · Best here: tier ${affix.bestTier}`}</p>
            {affix.lines.map(line => {
                const label = tierLabel(affix, line.index);
                const copied = answer.lines.find(value => value.index === line.index);
                const rolls = line.rolls.filter(roll => roll.range);
                return <p key={line.index}>{copied?.text}{copied?.marks && ` (${copied.marks})`}
                    {label && <small className='quiet'> · {label}</small>}
                    {rolls.map((roll, position) => <small className='quiet' key={position}>
                        {roll.value == null ? ' · Separate roll not shown' : roll.percent != null ? ` · ${roll.percent}% through the range` : ''}
                    </small>)}
                </p>;
            })}
        </div>
    ))}</div>
);

const ItemResult = ({ answer }: { answer: ModifierAnswer }) => {
    const written = new Set([...answer.common, ...answer.alternatives.flatMap(option => option.affixes)].flatMap(affix => affix.lines.map(line => line.index)));
    return (
        <>
            <Section title={answer.name || 'Copied item'}>
                {answer.base && <p className='quiet'>{answer.base.name}{answer.itemLevel > 0 && `, item level ${answer.itemLevel}`}</p>}
                {guidance[answer.status] && <p className='quiet'>{guidance[answer.status]}</p>}
                {answer.common.length > 0 && <Affixes affixes={answer.common} answer={answer} />}
                {answer.alternatives.map((option, index) => (
                    <details key={index} open={index < 2}>
                        <summary>{index === 0 ? 'Either' : 'Or'}: {option.affixes.map(affix => affix.name).join(', ') || 'no other modifier'}</summary>
                        <Affixes affixes={option.affixes} answer={answer} />
                    </details>
                ))}
                {answer.lines.filter(line => !written.has(line.index)).map(line => <p key={line.index}>
                    {line.text}{line.marks && ` (${line.marks})`}
                    {answer.status === 'unexplained' && <small className='quiet'> · No single modifier explains this line.</small>}
                </p>)}
                {answer.slots && <OpenSlots slots={answer.slots} />}
            </Section>
            {answer.base && answer.itemLevel > 0 && answer.slots && <>
                {['searchLimit', 'partial', 'unexplained'].includes(answer.status) && !answer.slots.lockedBy && <p className='quiet'>Some groups are not known. The pool may include modifiers already on the item.</p>}
                {answer.status === 'ambiguous' && <p className='quiet'>The pool includes families that could fit at least one explanation.</p>}
                <ModifierPoolView baseId={answer.base.id} itemLevel={answer.itemLevel} blockedPrefixes={answer.prefixGroupsToExclude}
                    blockedSuffixes={answer.suffixGroupsToExclude} possible={answer.possibleGroups}
                    prefixes={answer.slots.mostPrefixes > 0} suffixes={answer.slots.mostSuffixes > 0} />
            </>}
        </>
    );
};

const BrowseBase = () => {
    const [result] = Equipment.use();
    const [itemClass, setClass] = useState('');
    const [baseId, setBaseId] = useState(0);
    const [itemLevel, setLevel] = useState('');
    const bases = result.data?.bases ?? [];
    const classes = [...new Set(bases.map(base => base.itemClass))];
    const level = Number(itemLevel);
    return <>
        <Section title='Look up a base' note={result.data?.dataDate ? `Equipment data dated ${result.data.dataDate}.` : undefined}>
            {!result.isAuthorized || result.hasExceptions || result.isReady && !result.isSuccess ? <Notice title='Could not load equipment' failed>Try opening this page again.</Notice> :
                !result.isReady ? <p className='quiet' role='status'>Loading equipment…</p> : <div className='bar'>
                    <div className='field'><label htmlFor='modifier-class'>Item class</label><select className='plain' id='modifier-class' value={itemClass}
                        onChange={event => { setClass(event.target.value); setBaseId(0); }}><option value=''>Choose a class</option>{classes.map(name => <option key={name}>{name}</option>)}</select></div>
                    <div className='field'><label htmlFor='modifier-base'>Base</label><select className='plain' id='modifier-base' value={baseId} disabled={!itemClass}
                        onChange={event => setBaseId(Number(event.target.value))}><option value={0}>Choose a base</option>
                        {bases.filter(base => base.itemClass === itemClass).map(base => <option key={base.id} value={base.id}>{base.name}</option>)}</select></div>
                    <div className='field'><label htmlFor='modifier-level'>Item level</label><input className='plain' id='modifier-level' type='number' min={1} max={100} value={itemLevel} onChange={event => setLevel(event.target.value)} /></div>
                </div>}
        </Section>
        {baseId > 0 && Number.isInteger(level) && level > 0 && level <= 100 && <ModifierPoolView baseId={baseId} itemLevel={level} prefixes suffixes />}
    </>;
};

const NotebookResult = ({ from }: { from: string }) => {
    const [source] = ModifiersFromItem.use({ itemId: from });
    if (!source.isAuthorized || source.hasExceptions || source.isReady && !source.isSuccess)
        return <Notice title='Could not load the item' failed>Try again from the notebook or paste the item here.</Notice>;
    if (!source.isReady) return <p role='status'>Loading the item…</p>;
    return source.data?.item ? <ItemResult answer={source.data.item} /> : <p className='quiet'>That item is not in the notebook. Paste a copy or look up its base.</p>;
};

export const ModifiersPage = () => {
    const location = useLocation();
    const state = location.state as { text?: unknown } | null;
    const text = typeof state?.text === 'string' ? state.text : '';
    return <Modifiers key={text ? location.key : undefined} initialText={text} />;
};

const Modifiers = ({ initialText }: { initialText: string }) => {
    const [params, setParams] = useSearchParams();
    const from = params.get('from') ?? '';
    const [text, setText] = useState(initialText);
    const [browsing, setBrowsing] = useState(!from && !text);
    const result = useModifierAnswer(browsing ? '' : text);
    return (
        <Page title='Modifiers' lead='See the tiers on copied gear, the room left, and what its base can still roll.'>
            <p className='quiet'>The equipment data tells us what can roll, not how likely it is. No odds are shown.</p>
            <div className='bar'>
                <Button outlined={browsing} label='Check an item' aria-pressed={!browsing} onClick={() => setBrowsing(false)} />
                <Button outlined={!browsing} label='Look up a base' aria-pressed={browsing} onClick={() => setBrowsing(true)} />
            </div>
            {browsing ? <BrowseBase /> : <>
                <Section title='Check an item'>
                    <div className='field'><label htmlFor='modifier-copy'>Paste an item copied with Ctrl+C or Ctrl+Alt+C</label>
                        <textarea className='plain' id='modifier-copy' spellCheck={false} rows={5} maxLength={8000} value={text} onChange={event => {
                            setText(event.target.value); if (from) setParams({}, { replace: true });
                        }} /></div>
                    <p className='quiet'>Ctrl+Alt+C includes the game’s tiers and groups lines that belong together.</p>
                </Section>
                {text.trim() ? !result ? <p className='quiet' role='status'>Checking…</p> :
                    result.answer ? <ItemResult answer={result.answer} /> : <Notice title='Could not check the item' failed>Try pasting it again.</Notice> :
                    from && <NotebookResult from={from} />}
            </>}
        </Page>
    );
};
