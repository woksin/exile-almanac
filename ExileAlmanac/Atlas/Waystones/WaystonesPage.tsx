import { useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice } from '../../Ui/QueryView';
import { CheckWaystones, type CheckedWaystone, type WaystoneCheck } from './Checking/Checking';
import { EarlierRuns } from './EarlierRuns';
import { AllWaystoneRules } from './Listing/Listing';
import { OpenedSection } from './OpenedSection';
import { RuleSection, type RuleDraft } from './RuleSection';
import { StoneCard } from './StoneCard';
import { TollOfModifiers } from './Toll/Toll';
import { TollSection } from './TollSection';
import { WaystoneWish } from './WaystoneWish';

const typingPause = 200;

const contentOf = (stone: CheckedWaystone) => JSON.stringify([stone.name, stone.tier, stone.modifiers.map(line => line.text), stone.properties.map(line => line.text)]);

// By content and not by place, so a card keeps saying it was opened when the order changes.
const keyOf = (stones: CheckedWaystone[], index: number) => {
    const content = contentOf(stones[index]);
    return `${content}:${stones.slice(0, index).filter(stone => contentOf(stone) === content).length}`;
};

export const WaystonesPage = () => {
    const [search] = useSearchParams();
    const [text, setText] = useState('');
    const [check, setCheck] = useState<WaystoneCheck>();
    const [message, setMessage] = useState('');
    const [map, setMap] = useState(search.get('map') ?? '');
    const [draft, setDraft] = useState<RuleDraft>({ wish: WaystoneWish.avoid, text: '', min: '', max: '', reason: search.get('reason') ?? '' });
    const [rules] = AllWaystoneRules.use();
    const [tolls] = TollOfModifiers.use();
    const textField = useRef<HTMLInputElement>(null);
    const fromDeath = search.has('reason');

    // Checked again when the rules change, so a new rule shows on the waystones at once.
    useEffect(() => {
        if (!text.trim()) return;
        let current = true;
        const timer = setTimeout(() => void Object.assign(new CheckWaystones(), { text }).execute().then(result => {
            if (!current) return;
            setMessage(failure(result));
            setCheck(result.isSuccess ? result.response : undefined);
        }), typingPause);
        return () => { current = false; clearTimeout(timer); };
    }, [text, rules.data]);

    useEffect(() => { if (fromDeath) textField.current?.focus(); }, [fromDeath]);

    // The game copies one item at a time, so each paste adds a waystone unless the old text is selected.
    const paste = (event: React.ClipboardEvent<HTMLTextAreaElement>) => {
        const { selectionStart, selectionEnd } = event.currentTarget;
        const pasted = event.clipboardData.getData('text');
        if (!text.trim() || selectionStart !== selectionEnd || !pasted.includes('Rarity:')) return;
        event.preventDefault();
        setText(`${text.trimEnd()}\n\n${pasted.trim()}\n`);
    };
    const makeRule = (pattern: string) => {
        setDraft({ ...draft, text: pattern, min: '', max: '' });
        textField.current?.focus();
    };
    const stones = text.trim() ? check?.stones ?? [] : [];
    const ownRules = rules.data ?? [];
    return (
        <Page title='Waystones' lead='Hold waystones against your own rules before you open one. The almanac does not know what is dangerous for you; your rules do.'>
            <div className='field waystone-paste'>
                <label htmlFor='waystone-text'>Hover over a waystone in the game, press Ctrl+C and paste it here. Paste more to compare them.</label>
                <textarea id='waystone-text' className='plain' rows={stones.length > 0 ? 4 : 8} spellCheck={false} value={text} onPaste={paste} onChange={event => setText(event.target.value)} placeholder={'Item Class: Waystones\nRarity: Rare\n…'} />
                {text && <div className='page-actions'><Button text size='small' label='Clear' onClick={() => { setText(''); setCheck(undefined); setMessage(''); }} /></div>}
            </div>
            <div role='status'>
                {text.trim() && message && <p className='bad'>{message}</p>}
                {text.trim() && check && stones.length === 0 && <Notice title='No waystone in this text'>Copy the waystone with Ctrl+C in the game and paste all of it, from the line that starts with Item Class. Only the English text is known.</Notice>}
                {stones.length > 0 && <p className='sr'>{plural(stones.length, 'waystone')} checked.</p>}
            </div>
            {stones.length > 0 && (
                <Section title={ownRules.length === 0 ? 'What they say' : stones.length > 1 ? 'In the order of your rules' : 'What your rules say'} note={ownRules.length === 0 ? 'Make a rule from a modifier you know, and the almanac holds every waystone against it.' : stones.length > 1 ? 'Fewest rules to avoid first, then most to look for. Those not identified come last.' : undefined}>
                    <ol className='stones'>{stones.map((stone, index) => <StoneCard key={keyOf(stones, index)} stone={stone} tolls={tolls.data ?? []} of={stones.length} hasRules={ownRules.length > 0} onRule={makeRule} />)}</ol>
                    {!!check?.otherItems && <p className='quiet'>{plural(check.otherItems, 'other item')} in the text left out.</p>}
                </Section>
            )}
            <OpenedSection />
            <TollSection tolls={tolls} rules={ownRules} onRule={makeRule} />
            <RuleSection rules={rules} draft={draft} onDraft={setDraft} textField={textField} />
            <EarlierRuns map={map} onMap={setMap} />
        </Page>
    );
};
