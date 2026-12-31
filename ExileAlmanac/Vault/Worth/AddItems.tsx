import { useEffect, useMemo, useState } from 'react';
import { Button } from '@cratis/components/Common';
import type { PriceLine } from '../../Market/Prices/Listing/Listing';
import { readCopiedItems } from '../Items/readItem';

interface AddItemsProps { prices: PriceLine[]; onAdd: (item: PriceLine, count: number, replace: boolean) => void }

/** Adds stacks by name, or by pasting copied items anywhere on the page. */
export const AddItems = ({ prices, onAdd }: AddItemsProps) => {
    const [name, setName] = useState('');
    const [count, setCount] = useState('1');
    const [message, setMessage] = useState('');
    const byName = useMemo(() => new Map(prices.map(line => [line.name.toLowerCase(), line])), [prices]);

    useEffect(() => {
        const paste = (event: ClipboardEvent) => {
            const items = readCopiedItems(event.clipboardData?.getData('text') ?? '');
            if (items.length === 0) return;
            event.preventDefault();
            const known = items.filter(item => byName.has(item.name.toLowerCase()));
            known.forEach(item => onAdd(byName.get(item.name.toLowerCase())!, item.count, false));
            const unknown = items.filter(item => !known.includes(item)).map(item => item.name);
            setMessage([
                known.length > 0 ? `Added ${known.map(item => `${item.count} × ${item.name}`).join(', ')}.` : '',
                unknown.length > 0 ? `No price is known for ${unknown.join(', ')}, so it was left out.` : ''
            ].filter(Boolean).join(' '));
        };
        window.addEventListener('paste', paste);
        return () => window.removeEventListener('paste', paste);
    }, [byName, onAdd]);

    const submit = (event: React.FormEvent) => {
        event.preventDefault();
        const line = byName.get(name.trim().toLowerCase());
        if (!line) { setMessage(`There is no item called “${name}” among the prices. Choose one from the list.`); return; }
        onAdd(line, Number(count), false);
        setMessage(`Added ${count} × ${line.name}.`);
        setName('');
        setCount('1');
    };

    return (
        <>
            <form className='bar' onSubmit={submit}>
                <div className='field'><label htmlFor='vault-item'>Item</label><input id='vault-item' className='plain' list='vault-items' required autoComplete='off' value={name} onChange={event => setName(event.target.value)} style={{ width: '17rem' }} /></div>
                <datalist id='vault-items'>{prices.map(line => <option key={line.id} value={line.name} />)}</datalist>
                <div className='field'><label htmlFor='vault-count'>How many</label><input id='vault-count' className='plain' type='number' min='1' max='1000000' step='1' required value={count} onChange={event => setCount(event.target.value)} style={{ width: '8rem' }} /></div>
                <Button type='submit' label='Add' />
            </form>
            <p className='quiet' role='status'>{message || 'Or point at a stack in the game, press Ctrl+C, and paste it anywhere on this page.'}</p>
        </>
    );
};
