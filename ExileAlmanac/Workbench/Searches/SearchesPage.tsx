import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { DiscardSearch } from './Discarding/Discarding';
import { AllSearches, type SavedSearch } from './Listing/Listing';
import { matchSearch } from './matchSearch';
import { SaveSearch } from './Saving/Saving';

const limit = 250;

export const SearchesPage = () => {
    const [searches] = AllSearches.use();
    const [editing, setEditing] = useState<Guid>();
    const [name, setName] = useState('');
    const [text, setText] = useState('');
    const [sample, setSample] = useState('');
    const [message, setMessage] = useState('');
    const [copied, setCopied] = useState('');
    const [save] = SaveSearch.use();
    const [discard] = DiscardSearch.use();
    const matches = matchSearch(text, sample);
    const broken = matches.find(match => match.error);
    const clear = () => { setEditing(undefined); setName(''); setText(''); };
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(save, { searchId: editing ?? Guid.create(), name, text }).execute();
        setMessage(failure(result));
        if (result.isSuccess) clear();
    };
    const copy = async (search: SavedSearch) => {
        try { await navigator.clipboard.writeText(search.text); setCopied(String(search.id)); }
        catch { setMessage('The browser did not allow copying. Select the text and copy it yourself.'); }
    };
    return (
        <Page title='Searches' lead='Texts for the search boxes in your stash, at vendors and on the waystone tab. Write one, test it on a real item, keep it.'>
            <QueryView result={searches} empty={<Notice title='No saved searches'>Write one below. For example, <code>"movement speed" "resistance"</code> finds items with both.</Notice>}>
                {all => (
                    <ul className='offers'>{all.map(search => (
                        <li key={String(search.id)} className='offer'><div className='offer-line'>
                            <h3>{search.name}</h3>
                            <code style={{ overflowWrap: 'anywhere' }}>{search.text}</code>
                            <div className='page-actions'>
                                <Button size='small' label={copied === String(search.id) ? 'Copied' : 'Copy'} aria-label={`Copy ${search.name}`} onClick={() => void copy(search)} />
                                <Button size='small' outlined label='Edit' aria-label={`Edit ${search.name}`} onClick={() => { setEditing(search.id as unknown as Guid); setName(search.name); setText(search.text); }} />
                                <Button size='small' text label='Remove' aria-label={`Remove ${search.name}`} onClick={() => void Object.assign(discard, { searchId: search.id }).execute().then(result => setMessage(failure(result)))} />
                            </div>
                        </div></li>
                    ))}</ul>
                )}
            </QueryView>
            <div className='columns'>
                <Section title={editing ? 'Change this search' : 'New search'}>
                    <form onSubmit={event => void submit(event)} style={{ display: 'grid', gap: '0.9rem' }}>
                        <div className='field'><label htmlFor='search-name'>What it finds</label><input id='search-name' className='plain' required maxLength={80} value={name} onChange={event => setName(event.target.value)} /></div>
                        <div className='field'><label htmlFor='search-text'>Search text</label><textarea id='search-text' className='plain' rows={3} required value={text} onChange={event => setText(event.target.value)} spellCheck={false} /><p className={text.length > limit ? 'bad' : 'quiet'}>{text.length} of {limit} characters</p></div>
                        {broken && <p role='alert' className='bad'>{broken.text}: {broken.error}</p>}
                        <div className='page-actions'><Button type='submit' label='Save' disabled={text.length > limit || !!broken} />{editing && <Button text label='Cancel' onClick={clear} />}</div>
                        {message && <p role='alert' className='bad'>{message}</p>}
                    </form>
                    <details style={{ marginTop: '1rem' }}><summary>How the game reads it</summary>
                        <ul className='plain-list quiet'>
                            <li>A space means both must match. Quotes keep words together.</li>
                            <li><code>a|b</code> matches either one.</li>
                            <li><code>!</code> in front leaves items out.</li>
                            <li><code>[5-9]\d%</code> matches 50% to 99%.</li>
                        </ul>
                    </details>
                </Section>
                <Section title='Test it' note='Tested line by line here, so the game may differ in rare cases.'>
                    <div className='field'><label htmlFor='search-sample'>An item, copied with Ctrl+C</label><textarea id='search-sample' className='plain' rows={9} value={sample} onChange={event => setSample(event.target.value)} spellCheck={false} /></div>
                    {sample && matches.length > 0 && (
                        <div role='status' style={{ marginTop: '0.8rem' }}>
                            <p className={matches.every(match => match.passes) ? 'good' : 'bad'}><strong>{matches.every(match => match.passes) ? 'The item is found.' : 'The item is not found.'}</strong></p>
                            <ul className='plain-list'>{matches.map((match, index) => <li key={index}><code>{match.text}</code> <span className='quiet'>{match.line ? `matches “${match.line}”` : 'matches nothing'}{match.negated ? ', and must not' : ''}</span></li>)}</ul>
                        </div>
                    )}
                </Section>
            </div>
        </Page>
    );
};
