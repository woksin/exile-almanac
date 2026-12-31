import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import type { PriceLine } from '../Prices/Listing/Listing';

/** Opens the exchange page of an item by its name. */
export const FindItem = ({ prices }: { prices: PriceLine[] }) => {
    const [name, setName] = useState('');
    const [message, setMessage] = useState('');
    const navigate = useNavigate();
    const byName = useMemo(() => new Map(prices.map(line => [line.name.toLowerCase(), line])), [prices]);
    const submit = (event: React.FormEvent) => {
        event.preventDefault();
        const line = byName.get(name.trim().toLowerCase());
        if (line) void navigate(`/exchange/${encodeURIComponent(line.id)}`);
        else setMessage(`There is no item called “${name}” on the exchange. Choose one from the list.`);
    };
    return (
        <>
            <form className='bar' onSubmit={submit}>
                <div className='field' style={{ flex: '1 1 14rem', maxWidth: '26rem' }}><label htmlFor='exchange-item'>Item</label><input id='exchange-item' className='plain' list='exchange-items' required autoComplete='off' value={name} onChange={event => setName(event.target.value)} /></div>
                <datalist id='exchange-items'>{prices.map(line => <option key={line.id} value={line.name} />)}</datalist>
                <Button type='submit' label='Show' />
            </form>
            <p role='status' className='quiet'>{message}</p>
        </>
    );
};
