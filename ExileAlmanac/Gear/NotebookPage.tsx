import { useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import type { Guid } from '@cratis/fundamentals';
import { MyCharacters } from '../Journal/Characters/Listing/Listing';
import { UnitPicker } from '../Market/UnitPicker';
import { useMarket } from '../Market/useMarket';
import { plural } from '../Ui/format';
import { Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { AboutNumbers, ItemNumbersComparison } from './ItemNumbersSummary';
import { ComparedLines } from './ComparedLines';
import { CompareItems } from './Comparing/Comparing';
import { KeepForm } from './KeepForm';
import { NotebookEntry } from './NotebookEntry';
import { ItemsInNotebook } from './Notebook/Notebook';

const Comparison = ({ first, second }: { first: Guid; second: Guid }) => {
    const [comparison] = CompareItems.use({ first, second });
    // Until the first answer arrives the query holds an empty object, whatever its type says.
    const found = comparison.data?.lines ? comparison.data : undefined;
    return (
        <Section title='Side by side' note='Lines that differ are marked.'>
            {found ? <>
                <ItemNumbersComparison first={found.first} second={found.second} before={found.firstNumbers} after={found.secondNumbers} />
                <ComparedLines first={found.first} second={found.second} lines={found.lines} />
            </> : <p className='quiet' role='status'>Loading…</p>}
        </Section>
    );
};

export const NotebookPage = () => {
    const { league, money } = useMarket();
    // In the address, so a search can be linked to.
    const [query, setQuery] = useSearchParams();
    const search = query.get('search') ?? '';
    const setSearch = (value: string) => setQuery(value ? { search: value } : {}, { replace: true });
    const [mod, setMod] = useState('');
    const [atLeast, setAtLeast] = useState('');
    const [picked, setPicked] = useState<Guid[]>([]);
    const [items] = ItemsInNotebook.use({ search, mod, atLeast: Number(atLeast || 0) });
    const [characters] = MyCharacters.use();
    const names = (characters.data ?? []).map(character => character.id);
    const isPicked = (id: Guid) => picked.some(one => String(one) === String(id));
    // A third pick takes the place of the oldest one.
    const pick = (id: Guid) => setPicked(isPicked(id) ? picked.filter(one => String(one) !== String(id)) : [...picked, id].slice(-2));
    const searching = Boolean(search || mod);
    return (
        <Page title='Notebook' lead='Items worth remembering: what they are, where they came from and what became of them.' actions={<UnitPicker />}>
            <KeepForm league={league} money={money} />
            {picked.length === 1 && <p className='quiet' role='status'>Choose one more item to compare.</p>}
            {picked.length === 2 && <Comparison key={picked.map(String).join()} first={picked[0]} second={picked[1]} />}
            <Section title='Your items' note={items.data?.length > 0 ? plural(items.data.length, 'item') : undefined}>
                <div className='bar' role='search'>
                    <div className='field' style={{ flex: '1 1 14rem' }}><label htmlFor='find-text'>Find in the item or your note</label><input id='find-text' className='plain' type='search' value={search} onChange={event => setSearch(event.target.value)} /></div>
                    <div className='field' style={{ flex: '1 1 14rem' }}><label htmlFor='find-mod'>With the modifier</label><input id='find-mod' className='plain' type='search' placeholder='Fire Resistance' value={mod} onChange={event => setMod(event.target.value)} /></div>
                    <div className='field'><label htmlFor='find-least'>At least</label><input id='find-least' className='plain' type='number' min='0' step='any' disabled={!mod} value={atLeast} onChange={event => setAtLeast(event.target.value)} style={{ width: '7rem' }} /></div>
                </div>
                <QueryView result={items} empty={searching
                    ? <Notice title='Nothing matches'>Try fewer words, or a lower number.</Notice>
                    : <Notice title='No items yet'>Copy an item in the game with Ctrl+C and paste it anywhere on this page.</Notice>}
                >
                    {all => <ul className='offers'>{all.map(item => <NotebookEntry key={String(item.id)} league={league} item={item} money={money} characters={names} picked={isPicked(item.id)} onPick={() => pick(item.id)} />)}</ul>}
                </QueryView>
                {items.data?.some(item => item.numbers) && <div style={{ marginTop: '1rem' }}><AboutNumbers /></div>}
                <p className='quiet' style={{ marginTop: '1rem' }}>Sales and the bases of crafts are matched by the text of the item, so an identical copy counts as the same item.</p>
            </Section>
        </Page>
    );
};
