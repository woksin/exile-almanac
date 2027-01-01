import { useEffect, useId, useRef, useState, type KeyboardEvent } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { Dialog } from '@cratis/components/Dialogs';
import { useMarket } from '../Market/useMarket';
import { plural } from '../Ui/format';
import { looksLikeCopy } from './ItemPaste/itemPaste';
import { MatchingThings } from './Matching/Matching';
import { asksForItem, matchingPages, recentPages } from './pages';
import { fromPage, fromThing, lookAtItem, type Result } from './results';

// Every other key is left to the text field.
const moves: Record<string, (at: number, count: number) => number> = {
    ArrowDown: (at, count) => (at + 1) % count,
    ArrowUp: (at, count) => (at - 1 + count) % count
};

const useResults = (text: string) => {
    const { pathname } = useLocation();
    const { league } = useMarket();
    const [things] = MatchingThings.use({ text: text.trim(), league });
    const typed = text.trim().length > 0;
    const results: Result[] = typed
        ? [...asksForItem(text) ? [lookAtItem] : [], ...matchingPages(text).map(fromPage), ...(Array.isArray(things.data) ? things.data : []).map(fromThing)]
        : recentPages(pathname).map(fromPage);
    return { results, typed, searching: typed && things.isPerforming };
};

const announcement = (typed: boolean, searching: boolean, count: number) => {
    if (searching) return '';
    if (!typed) return count ? `${plural(count, 'page')} you opened last` : '';
    return count ? plural(count, 'result') : 'Nothing found';
};

export const FindDialog = ({ onClose, onItem }: { onClose: () => void; onItem: (text: string) => void }) => {
    const [text, setText] = useState('');
    const [active, setActive] = useState(0);
    const input = useRef<HTMLInputElement>(null);
    const list = useRef<HTMLUListElement>(null);
    const listId = useId();
    const navigate = useNavigate();
    const { results, typed, searching } = useResults(text);
    const current = Math.min(active, results.length - 1);
    const optionId = (index: number) => `${listId}-${index}`;

    // The dialog focuses its title in the next frame; the text field takes over in the one after.
    useEffect(() => {
        let frame = requestAnimationFrame(() => { frame = requestAnimationFrame(() => input.current?.focus()); });
        return () => cancelAnimationFrame(frame);
    }, []);
    useEffect(() => { list.current?.children[current]?.scrollIntoView({ block: 'nearest' }); }, [current]);

    const open = (result: Result) => {
        if (result === lookAtItem) return onItem('');
        onClose();
        navigate(result.to);
    };

    const onKeyDown = (event: KeyboardEvent) => {
        const move = moves[event.key];
        if (move && results.length) {
            event.preventDefault();
            setActive(move(current, results.length));
        } else if (event.key === 'Enter' && results[current]) {
            event.preventDefault();
            open(results[current]);
        }
    };

    return (
        <Dialog title='Find' width='min(38rem, calc(100vw - 1.5rem))' buttons={null} dismissable onCancel={() => { onClose(); return true; }}>
            <div className='find'>
                <input
                    ref={input} className='plain' type='text' value={text} autoComplete='off' spellCheck={false}
                    placeholder='A page, character, map, price or item' aria-label='Find'
                    role='combobox' aria-autocomplete='list' aria-expanded={results.length > 0} aria-controls={listId}
                    aria-activedescendant={results.length ? optionId(current) : undefined}
                    onChange={event => { setText(event.target.value); setActive(0); }} onKeyDown={onKeyDown}
                    onPaste={event => {
                        const copy = event.clipboardData.getData('text');
                        if (looksLikeCopy(copy)) { event.preventDefault(); onItem(copy); }
                    }}
                />
                {!typed && results.length > 0 && <p className='find-note'>Opened last</p>}
                <ul ref={list} id={listId} role='listbox' aria-label={typed ? 'Results' : 'Pages opened last'} className='find-list'>
                    {results.map((result, index) => (
                        <li
                            key={result.id} id={optionId(index)} role='option' aria-selected={index === current}
                            onMouseDown={event => event.preventDefault()} onMouseMove={() => setActive(index)} onClick={() => open(result)}
                        >
                            <span className='find-name'>{result.name}{result.detail && <small>{result.detail}</small>}</span>
                            <span className='find-kind'>{result.kind}</span>
                        </li>
                    ))}
                </ul>
                {typed && !searching && results.length === 0 && <p className='find-note'>Nothing found. Try fewer letters.</p>}
                {!typed && <Button outlined label={lookAtItem.name} onClick={() => onItem('')} />}
                <p className='sr-only' role='status'>{announcement(typed, searching, results.length)}</p>
            </div>
        </Dialog>
    );
};
