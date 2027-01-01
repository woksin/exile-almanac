import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { plural } from '../../Ui/format';
import type { CheckedLine, CheckedWaystone } from './Checking/Checking';
import { OpenWaystone } from './Opening/Opening';
import { TierMark } from './TierMark';
import type { ModifierToll } from './Toll/Toll';
import { certainty, deathCounts } from './tollWords';
import { WaystoneWish } from './WaystoneWish';

/** What the player's own rules say. It never says whether a waystone is good or dangerous. */
const verdict = ({ toAvoid, toLookFor, unidentified }: CheckedWaystone, hasRules: boolean) => {
    if (toAvoid > 0 && toLookFor > 0) return { tone: 'avoid', text: `Your rules say both: ${toAvoid} to avoid, ${toLookFor} to look for` };
    if (toAvoid > 0) return { tone: 'avoid', text: toAvoid === 1 ? 'Your rule says avoid' : `${toAvoid} of your rules say avoid` };
    if (toLookFor > 0) return { tone: 'look', text: toLookFor === 1 ? 'Your rule says look for this' : `${toLookFor} of your rules say look for this` };
    if (unidentified) return { tone: '', text: 'Not identified, so your rules cannot judge it yet' };
    return { tone: '', text: hasRules ? 'None of your rules is about this one' : '' };
};

const toneOf = (line: CheckedLine) =>
    line.hits.some(hit => hit.wish === WaystoneWish.avoid) ? 'avoid' : line.hits.length > 0 ? 'look' : '';

const Line = ({ line, toll, onRule }: { line: CheckedLine; toll?: ModifierToll; onRule?: (text: string) => void }) => (
    <li className={`stone-line ${toneOf(line)}`}>
        <div>
            <span>{line.text}</span>
            {line.hits.map(hit => (
                <p key={String(hit.ruleId)} className={hit.wish === WaystoneWish.avoid ? 'bad' : 'good'}>
                    Your rule says {hit.wish === WaystoneWish.avoid ? 'avoid' : 'look for'}{hit.reason ? <>: <q>{hit.reason}</q></> : ''}
                </p>
            ))}
            {toll?.enough && <p className='quiet'>Yours: {deathCounts(toll)}. {certainty(toll)}.</p>}
        </div>
        {line.hits.length === 0 && onRule && <Button text size='small' label='Make a rule' aria-label={`Make a rule from ${line.text}`} onClick={() => onRule(line.pattern)} />}
    </li>
);

/** Says the player is opening this waystone, so the next map in the log gets its modifiers. */
const OpenThis = ({ stone, label = 'I am opening this one' }: { stone: CheckedWaystone; label?: string }) => {
    const [message, setMessage] = useState('');
    const [opened, setOpened] = useState(false);
    const [busy, setBusy] = useState(false);
    const open = async () => {
        setBusy(true);
        const result = await Object.assign(new OpenWaystone(), {
            waystoneId: Guid.create(), name: stone.name, rarity: stone.rarity, tier: stone.tier, corrupted: stone.corrupted, unidentified: stone.unidentified,
            properties: stone.properties.map(line => line.text), modifiers: stone.modifiers.map(line => line.text)
        }).execute();
        setBusy(false);
        setMessage(failure(result));
        setOpened(result.isSuccess);
    };
    return (
        <div role='status'>
            {opened
                ? <p className='good'>Written down. It belongs to the next new map you open within 15 minutes.</p>
                : <Button outlined size='small' label={label} aria-label={label === 'I am opening this one' ? `I am opening ${stone.name}` : label} disabled={busy} onClick={() => void open()} />}
            {message && <p className='bad'>{message}</p>}
        </div>
    );
};

export const StoneCard = ({ stone, of, hasRules, tolls, onRule, openLabel }: { stone: CheckedWaystone; of: number; hasRules: boolean; tolls: ModifierToll[]; onRule?: (text: string) => void; openLabel?: string }) => {
    const { tone, text } = verdict(stone, hasRules);
    const about = [stone.rarity, stone.corrupted && 'corrupted', stone.unidentified && 'not identified'].filter(Boolean).join(', ');
    return (
        <li className={`stone ${tone}`}>
            <header>
                <div>
                    <h3>{stone.name}</h3>
                    <p className='quiet'>{stone.tier > 0 ? `Tier ${stone.tier}` : 'Tier not in the text'}{about && `, ${about}`}</p>
                </div>
                <TierMark tier={stone.tier} />
            </header>
            {text && <p className='stone-verdict'>{of > 1 && <span className='quiet'>Place {stone.rank} of {of}. </span>}{text}</p>}
            {stone.modifiers.length > 0
                ? <ul aria-label={`Modifiers of ${stone.name}`}>{stone.modifiers.map((line, index) => <Line key={index} line={line} toll={tolls.find(toll => toll.pattern.toLowerCase() === line.pattern.toLowerCase())} onRule={onRule} />)}</ul>
                : <p className='quiet'>{stone.unidentified ? 'Identify it and copy it again to see its modifiers.' : 'No modifiers.'}</p>}
            {stone.properties.length > 0 && (
                <details open={stone.properties.some(line => line.hits.length > 0)}>
                    <summary>{plural(stone.properties.length, 'property', 'properties')}</summary>
                    <ul aria-label={`Properties of ${stone.name}`}>{stone.properties.map((line, index) => <Line key={index} line={line} onRule={onRule} />)}</ul>
                </details>
            )}
            <OpenThis stone={stone} label={openLabel} />
        </li>
    );
};
