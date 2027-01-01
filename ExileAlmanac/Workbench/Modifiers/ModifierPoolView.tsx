import { useState } from 'react';
import { Column, DataTableForObservableQuery } from '@cratis/components/DataTables';
import { Section } from '../../Ui/Page';
import { useSettled } from '../../Ui/useSettled';
import { ModifierFamilies, type ModifierFamiliesParameters, type RollableModifier } from './RollableModifier';

interface PoolProps {
    baseId: number;
    itemLevel: number;
    prefixes: boolean;
    suffixes: boolean;
    blockedPrefixes?: string[];
    blockedSuffixes?: string[];
    possible?: string[];
}

export const ModifierPoolView = ({ baseId, itemLevel, prefixes, suffixes, blockedPrefixes, blockedSuffixes, possible }: PoolProps) => {
    const [search, setSearch] = useState('');
    const words = useSettled(search.trim());
    const args = { baseId, itemLevel, possible: possible?.join('|') ?? '' };
    if (!prefixes && !suffixes) return null;
    return (
        <Section title='What can still roll'>
            <div className='field'><label htmlFor='modifier-search'>Search modifiers</label><input id='modifier-search' className='plain' maxLength={120} value={search} onChange={event => setSearch(event.target.value)} /></div>
            {(['prefix', 'suffix'] as const).filter(side => side === 'prefix' ? prefixes : suffixes).map(side => (
                <div key={side}>
                    <h3>{side === 'prefix' ? 'Prefixes' : 'Suffixes'}</h3>
                    <DataTableForObservableQuery<ModifierFamilies, RollableModifier, ModifierFamiliesParameters> key={`${baseId}:${itemLevel}:${words}`} query={ModifierFamilies} queryArguments={{ ...args, side, present: (side === 'prefix' ? blockedPrefixes : blockedSuffixes)?.join('|') ?? '' }}
                        dataKey='id' mobileLayout='cards' serverQuery={{ toArguments: () => ({ search: words }) }} emptyMessage={words ? 'No modifiers match. Try fewer words.' : 'No more of this kind can roll at this item level.'}>
                        <Column<RollableModifier> field='words' header='Modifier' sortable body={row => <>{row.words.split('\n').join('; ')}{row.mayAlreadyBeOnItem && <small className='quiet'> (may already be on this item)</small>}</>} />
                        <Column<RollableModifier> field='tier' header='Best tier here' sortable body={row => `Tier ${row.tier} of ${row.tierCount}`} />
                        <Column<RollableModifier> field='nextLevel' header='Next better tier' sortable body={row => row.nextLevel ? `Item level ${row.nextLevel}` : 'None'} />
                    </DataTableForObservableQuery>
                </div>
            ))}
        </Section>
    );
};
