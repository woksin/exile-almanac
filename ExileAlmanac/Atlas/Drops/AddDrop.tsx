import { useMemo, useRef, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDateTime, plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { LogDrop } from './Finding/Finding';
import type { DropRun } from './Maps/Maps';

const mostSuggestions = 8;
const isCopied = (text: string) => text.includes('Rarity:');
const eachCopied = (text: string) => text.split(/(?=^Item Class:)/m).filter(item => item.trim());

interface AddDropProps { league: string; names: string[]; runs: DropRun[]; logging: boolean }

/** One field for both ways: type a name and press Enter, or paste copied items and they are added at once. */
export const AddDrop = ({ league, names, runs, logging }: AddDropProps) => {
    const [text, setText] = useState('');
    const [runId, setRunId] = useState('');
    const [message, setMessage] = useState('');
    const [added, setAdded] = useState('');
    const [busy, setBusy] = useState(false);
    const field = useRef<HTMLInputElement>(null);
    const [command] = LogDrop.use();
    const latest = useMemo(() => runs.reduce<DropRun | undefined>((last, run) => !last || new Date(run.endedAt) > new Date(last.endedAt) ? run : last, undefined), [runs]);
    // The browser only offers what matches the whole field, so a typed number goes in front of each suggestion.
    const suggestions = useMemo(() => {
        const [, count, name] = /^(\d+\s*[x×]?\s+)?(.*)$/.exec(text.trimStart()) ?? [];
        const wanted = (name ?? '').trim().toLowerCase();
        return wanted.length < 2 ? [] : names.filter(one => one.toLowerCase().includes(wanted)).slice(0, mostSuggestions).map(one => `${count ?? ''}${one}`);
    }, [names, text]);

    const add = async (items: string[]) => {
        if (busy) return;
        setBusy(true);
        setMessage('');
        setAdded('');
        let done = 0;
        let problem = '';
        for (const item of items) {
            problem = failure(await Object.assign(command, { dropId: Guid.create(), league, text: item, runId }).execute());
            if (problem) break;
            done++;
        }
        const map = runs.find(run => run.id === runId) ?? latest;
        if (done > 0) setAdded(`Added ${items.length === 1 && !isCopied(items[0]) ? items[0].trim() : plural(done, 'copied item')}${map ? ` to ${map.areaName}` : ''}.`);
        setMessage(problem && items.length > 1 ? `Item ${done + 1} of ${items.length} was not added, nor any after it. ${problem}` : problem);
        if (!problem) setText('');
        setBusy(false);
        field.current?.focus();
    };
    const paste = (event: React.ClipboardEvent) => {
        const copied = event.clipboardData.getData('text');
        if (!isCopied(copied)) return;
        event.preventDefault();
        void add(eachCopied(copied));
    };
    return (
        <Section title='Add a drop' note={logging ? undefined : 'You are not logging now. A drop you add is kept and valued, but its map does not count in the rates.'}>
            <form className='bar' onSubmit={event => { event.preventDefault(); void add([text]); }}>
                <div className='field drop-wide'>
                    <label htmlFor='drop-text'>What dropped</label>
                    <input ref={field} id='drop-text' className='plain' required autoComplete='off' list='drop-names' aria-describedby='drop-help' value={text} onChange={event => setText(event.target.value)} onPaste={paste} />
                    <datalist id='drop-names'>{suggestions.map(name => <option key={name} value={name} />)}</datalist>
                </div>
                <div className='field'>
                    <label htmlFor='drop-map'>In which map</label>
                    <select id='drop-map' className='plain' value={runId} onChange={event => setRunId(event.target.value)}>
                        <option value=''>{latest ? `The latest (${latest.areaName})` : 'The latest'}</option>
                        {runs.map(run => <option key={run.id} value={run.id}>{run.areaName}, {formatDateTime(run.startedAt)}</option>)}
                    </select>
                </div>
                <Button type='submit' label='Add drop' disabled={busy} />
            </form>
            <p id='drop-help' className='quiet'>Type a name and press Enter, such as 3 Divine Orb. Or copy items in the game with Ctrl+C and paste them here: they are added at once.</p>
            <p role='status' className='good'>{added}</p>
            {message && <p role='alert' className='bad'>{message}</p>}
        </Section>
    );
};
