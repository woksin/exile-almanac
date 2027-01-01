import { useState } from 'react';
import { Section } from '../../Ui/Page';
import { QueryView } from '../../Ui/QueryView';
import { useSettled } from '../../Ui/useSettled';
import { ModifierFamilies, type RollableModifier } from './RollableModifier';

interface PoolProps {
    baseId: number;
    itemLevel: number;
    prefixes: boolean;
    suffixes: boolean;
    blockedPrefixes?: string[];
    blockedSuffixes?: string[];
    possible?: string[];
}

interface SideProps {
    title: string;
    side: 'prefix' | 'suffix';
    baseId: number;
    itemLevel: number;
    present?: string[];
    possible?: string[];
    search: string;
}

/** What a modifier is about, without its numbers, so that related ones stand together. */
const subject = (row: RollableModifier) => row.words.replace(/[^\p{L} ]/gu, '').trim().toLowerCase();

const RollableSide = ({ title, side, baseId, itemLevel, present, possible, search }: SideProps) => {
    const [result] = ModifierFamilies.use({ baseId, itemLevel, side, present: present?.join('|') ?? '', possible: possible?.join('|') ?? '', search });
    return (
        <div>
            <h3>{title}</h3>
            <QueryView result={result} empty={<p className='quiet'>{search ? 'No modifiers match. Try fewer words.' : 'No more of this kind can roll at this item level.'}</p>}>
                {rows => (
                    <ul className='plain-list rollable'>
                        {[...rows].sort((a, b) => subject(a).localeCompare(subject(b))).map(row => (
                            <li key={row.id}>
                                {row.words.split('\n').map((line, index) => <span key={index}>{line}</span>)}
                                <small className='quiet'>
                                    {row.tier === 1 ? `Best of ${row.tierCount} tiers` : `Tier ${row.tier} of ${row.tierCount}`}
                                    {row.nextLevel > 0 && ` · a better tier from item level ${row.nextLevel}`}
                                    {row.mayAlreadyBeOnItem && ' · may already be on this item'}
                                </small>
                            </li>
                        ))}
                    </ul>
                )}
            </QueryView>
        </div>
    );
};

export const ModifierPoolView = ({ prefixes, suffixes, blockedPrefixes, blockedSuffixes, ...pool }: PoolProps) => {
    const [search, setSearch] = useState('');
    const words = useSettled(search.trim());
    if (!prefixes && !suffixes) return null;
    return (
        <Section title='What can still roll'>
            <p className='quiet'>The best roll of each kind at this item level.</p>
            <div className='field'><label htmlFor='modifier-search'>Search modifiers</label><input id='modifier-search' className='plain' maxLength={120} value={search} onChange={event => setSearch(event.target.value)} /></div>
            <div className='affix-columns'>
                {prefixes && <RollableSide {...pool} title='Prefixes' side='prefix' present={blockedPrefixes} search={words} />}
                {suffixes && <RollableSide {...pool} title='Suffixes' side='suffix' present={blockedSuffixes} search={words} />}
            </div>
        </Section>
    );
};
