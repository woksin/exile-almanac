import { useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { UnitPicker } from '../../Market/UnitPicker';
import { useMarket } from '../../Market/useMarket';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { formatDateTime, formatDuration, formatPercent, plural } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { Notice, QueryView } from '../../Ui/QueryView';
import { useNow } from '../../Ui/useNow';
import { readCopiedItems } from '../Items/readItem';
import { SalesInLeague, type Sale } from './Listing/Listing';
import { SaleState } from './Listing/SaleState';
import { OfferItem } from './Offering/Offering';
import { RepriceItem } from './Repricing/Repricing';
import { SellItem } from './Selling/Selling';
import { WithdrawItem } from './Withdrawing/Withdrawing';

const OfferForm = ({ league, money }: { league: string; money: Money }) => {
    const [text, setText] = useState('');
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [message, setMessage] = useState('');
    const [command] = OfferItem.use();
    const item = useMemo(() => readCopiedItems(text)[0], [text]);
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        Object.assign(command, { saleId: Guid.create(), league, itemText: text, askingDivine: money.toDivine(Number(amount), unit) });
        const result = await command.execute();
        setMessage(failure(result));
        if (result.isSuccess) { setText(''); setAmount(''); }
    };
    return (
        <form onSubmit={event => void submit(event)}>
            <div className='field' style={{ marginBottom: '0.9rem' }}>
                <label htmlFor='offer-text'>The item, copied in the game with Ctrl+C</label>
                <textarea id='offer-text' className='plain' rows={item ? 4 : 3} required value={text} onChange={event => setText(event.target.value)} />
                <p className='quiet' role='status'>{item ? `${item.name}${item.base ? `, ${item.base}` : ''} (${item.rarity})` : text ? 'This does not look like a copied item.' : ''}</p>
            </div>
            <div className='bar'>
                <PriceInput id='offer-price' label='Asking price' amount={amount} unit={unit} onAmount={setAmount} onUnit={setUnit} />
                <Button type='submit' label='Add to sales' disabled={!item} />
            </div>
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};

const Offer = ({ sale, money, now }: { sale: Sale; money: Money; now: number }) => {
    const asked = sale.asked[sale.asked.length - 1];
    const [editing, setEditing] = useState<'sold' | 'reprice'>();
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [message, setMessage] = useState('');
    const [sell] = SellItem.use();
    const [reprice] = RepriceItem.use();
    const [withdraw] = WithdrawItem.use();
    const open = (what: 'sold' | 'reprice') => {
        const start: RealUnit = asked.divine >= 1 ? 'divine' : 'exalted';
        setUnit(start);
        setAmount(String(Number(money.inUnit(asked.divine, start).toPrecision(4))));
        setMessage('');
        setEditing(what);
    };
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const divine = money.toDivine(Number(amount), unit);
        const result = editing === 'sold'
            ? await Object.assign(sell, { saleId: sale.id, divine }).execute()
            : await Object.assign(reprice, { saleId: sale.id, askingDivine: divine }).execute();
        setMessage(failure(result));
        if (result.isSuccess) setEditing(undefined);
    };
    const takeDown = async () => setMessage(failure(await Object.assign(withdraw, { saleId: sale.id }).execute()));
    return (
        <li className='offer'>
            <div className='offer-line'>
                <div><h3>{sale.item.name}</h3><p className='quiet'>{[sale.item.base, sale.item.level > 0 ? `item level ${sale.item.level}` : ''].filter(Boolean).join(', ')}</p></div>
                <p><strong>{money.format(asked.divine)}</strong>{sale.asked.length > 1 && <span className='quiet'> first asked {money.format(sale.asked[0].divine)}</span>}<br /><span className='quiet'>for sale {formatDuration((now - new Date(sale.asked[0].at).getTime()) / 1000)}</span></p>
                <div className='page-actions'>
                    <Button size='small' label='Sold' onClick={() => open('sold')} />
                    <Button size='small' outlined label='Change price' onClick={() => open('reprice')} />
                    <Button size='small' text label='Take down' onClick={() => void takeDown()} />
                </div>
            </div>
            {editing && (
                <form className='bar' onSubmit={event => void submit(event)}>
                    <PriceInput id={`price-${String(sale.id)}`} label={editing === 'sold' ? 'Sold for' : 'New asking price'} amount={amount} unit={unit} onAmount={setAmount} onUnit={setUnit} />
                    <Button type='submit' label={editing === 'sold' ? 'Save sale' : 'Save price'} />
                    <Button text label='Cancel' onClick={() => setEditing(undefined)} />
                </form>
            )}
            {message && <p role='alert' className='bad'>{message}</p>}
            {sale.item.lines.length > 0 && <details><summary>Item details</summary><ul className='plain-list'>{sale.item.lines.map((line, index) => <li key={index}>{line}</li>)}</ul></details>}
        </li>
    );
};

const seconds = (sale: Sale) => (new Date(sale.closedAt!).getTime() - new Date(sale.asked[0].at).getTime()) / 1000;
const median = (values: number[]) => [...values].sort((one, other) => one - other)[Math.floor(values.length / 2)];

export const SalesPage = () => {
    const { league, money } = useMarket();
    const [sales] = SalesInLeague.use({ league });
    const now = useNow();
    return (
        <Page title='Sales' lead='What you put up for sale, how long it took, and how far from the first price it went.' actions={<UnitPicker />}>
            <Section title='Put something up for sale' note='This is your own record. Listing the item in the game is still up to you.'><OfferForm league={league} money={money} /></Section>
            <QueryView result={sales} empty={<Notice title='Nothing for sale yet'>Add an item above when you list it, and mark it sold when it goes.</Notice>}>
                {all => {
                    const offered = all.filter(sale => sale.state === SaleState.offered);
                    const sold = all.filter(sale => sale.state === SaleState.sold);
                    const closed = all.filter(sale => sale.state !== SaleState.offered);
                    const got = sold.reduce((sum, sale) => sum + sale.soldDivine, 0);
                    const asked = sold.reduce((sum, sale) => sum + sale.asked[0].divine, 0);
                    return (
                        <>
                            {sold.length > 0 && (
                                <Figures>
                                    <Figure label='Earned' value={money.format(got)} />
                                    <Figure label='Sold' value={plural(sold.length, 'item')} />
                                    <Figure label='Typical time to sell' value={formatDuration(median(sold.map(seconds)))} />
                                    <Figure label='Against the first price' value={formatPercent(got / asked - 1)} />
                                </Figures>
                            )}
                            {offered.length > 0 && <Section title='For sale' note={`${plural(offered.length, 'item')}, asking ${money.format(offered.reduce((sum, sale) => sum + sale.asked[sale.asked.length - 1].divine, 0))} in all.`}><ul className='offers'>{offered.map(sale => <Offer key={String(sale.id)} sale={sale} money={money} now={now} />)}</ul></Section>}
                            {closed.length > 0 && (
                                <Section title='Closed'>
                                    <div className='table-scroll'><table className='ledger'>
                                        <thead><tr><th>Item</th><th>When</th><th className='r'>First asked</th><th className='r'>Got</th><th className='r'>Took</th></tr></thead>
                                        <tbody>{closed.map(sale => (
                                            <tr key={String(sale.id)}><td>{sale.item.name}</td><td>{formatDateTime(sale.closedAt!)}</td><td className='r'>{money.format(sale.asked[0].divine)}</td><td className='r'>{sale.state === SaleState.sold ? money.format(sale.soldDivine) : 'taken down'}</td><td className='r'>{formatDuration(seconds(sale))}</td></tr>
                                        ))}</tbody>
                                    </table></div>
                                </Section>
                            )}
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
