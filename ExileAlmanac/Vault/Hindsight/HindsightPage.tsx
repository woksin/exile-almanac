import { Link } from 'react-router-dom';
import { UnitPicker } from '../../Market/UnitPicker';
import type { Money } from '../../Market/units';
import { useMarket } from '../../Market/useMarket';
import { formatDate, formatDateTime, plural } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { CraftsInHindsight } from './Crafting/Crafting';
import { HoldingInHindsight } from './Holding/Holding';
import { type SaleHindsight, SalesInHindsight } from './Selling/Selling';

const signed = (value: number, money: Money) => `${value > 0 ? '+' : ''}${money.format(value)}`;
const week = 7 * 86400000;

const SoldTable = ({ sales, money }: { sales: SaleHindsight[]; money: Money }) => {
    const up = sales.filter(sale => sale.thenDivine && sale.nowDivine! > sale.thenDivine).length;
    const down = sales.filter(sale => sale.thenDivine && sale.nowDivine! < sale.thenDivine).length;
    const weekLater = (sale: SaleHindsight) => sale.weekLaterDivine ? money.format(sale.weekLaterDivine)
        : new Date(sale.soldAt).getTime() + week > Date.now() ? `known ${formatDate(new Date(new Date(sale.soldAt).getTime() + week))}` : 'not known';
    return (
        <>
            {up + down > 0 && <p>The exchange price is higher now for {up} of these {plural(sales.length, 'sale')} and lower for {down}. What it did after you sold was not known when you sold, so that part is luck.</p>}
            <div className='table-scroll'>
                <table className='ledger'>
                    <thead><tr><th>Sold</th><th>When</th><th className='r'>You got</th><th className='r'>Exchange then</th><th className='r'>A week after</th><th className='r'>Now</th></tr></thead>
                    <tbody>{sales.map(sale => (
                        <tr key={sale.id}>
                            <td>{sale.count > 1 && `${sale.count} × `}<Link to={`/prices/${encodeURIComponent(sale.itemId!)}`}>{sale.name}</Link></td>
                            <td>{formatDate(sale.soldAt)}</td>
                            <td className='r'>{money.format(sale.soldDivine)}</td>
                            <td className='r'>{sale.thenDivine ? money.format(sale.thenDivine) : 'not known'}</td>
                            <td className='r'>{weekLater(sale)}</td>
                            <td className='r'>{money.format(sale.nowDivine!)}</td>
                        </tr>
                    ))}</tbody>
                </table>
            </div>
            <p className='quiet' style={{ marginTop: '0.75rem' }}>A stack is compared as a whole: what you got for it, beside the price of that many on the exchange.</p>
        </>
    );
};

const Sales = ({ league, money }: { league: string; money: Money }) => {
    const [sales] = SalesInHindsight.use({ league });
    return (
        <Section title='What you sold' note='Beside the exchange price then and later.'>
            <QueryView result={sales} empty={<Notice title='No sales yet' actions={<Link to='/sales'>Go to sales</Link>}>Mark an item as sold on the Sales page and it is compared here.</Notice>}>
                {rows => {
                    const priced = rows.filter(sale => sale.itemId);
                    const others = rows.filter(sale => !sale.itemId);
                    return (
                        <>
                            {priced.length > 0 && <SoldTable sales={priced} money={money} />}
                            {others.length > 0 && <p className='quiet' style={{ marginTop: '0.75rem' }}>{plural(others.length, 'sale')} left out, because there is no exchange price to compare with: {others.slice(0, 6).map(sale => sale.name).join(', ')}{others.length > 6 && ` and ${others.length - 6} more`}. Rare and unique items never have one, as they are not traded on the currency exchange.</p>}
                        </>
                    );
                }}
            </QueryView>
        </Section>
    );
};

const Holding = ({ league, money }: { league: string; money: Money }) => {
    const [counts] = HoldingInHindsight.use({ league });
    return (
        <Section title='What you kept' note='Compared with selling everything for Divine Orbs at each count.'>
            <QueryView result={counts} empty={<Notice title='No vault count yet' actions={<Link to='/worth'>Count your vault</Link>}>After a count, this shows what keeping those items did compared with having sold them.</Notice>}>
                {rows => {
                    const total = rows.reduce((sum, row) => sum + row.laterDivine - row.divine, 0);
                    return (
                        <>
                            <Figures>
                                <Figure label='Keeping your items instead of selling' value={signed(total, money)} />
                                <Figure label='Counts it did better than selling' value={`${rows.filter(row => row.laterDivine > row.divine).length} of ${rows.length}`} />
                            </Figures>
                            <div className='table-scroll' style={{ marginTop: '1rem' }}>
                                <table className='ledger'>
                                    <thead><tr><th>Counted</th><th>Kept until</th><th className='r'>Selling gave</th><th className='r'>Keeping gave</th><th className='r'>Difference</th><th>Mostly from</th><th className='r'>Same items now</th></tr></thead>
                                    <tbody>{rows.map(row => (
                                        <tr key={String(row.at)}>
                                            <td>{formatDateTime(row.at)}</td>
                                            <td>{row.until ? formatDateTime(row.until) : 'now'}</td>
                                            <td className='r'>{money.format(row.divine)}</td>
                                            <td className='r'>{money.format(row.laterDivine)}</td>
                                            <td className='r'>{signed(row.laterDivine - row.divine, money)}</td>
                                            <td>{row.mostFrom ? `${row.mostFrom} (${signed(row.mostDivine, money)})` : 'nothing moved'}</td>
                                            <td className='r quiet'>{money.format(row.nowDivine)}</td>
                                        </tr>
                                    ))}</tbody>
                                </table>
                            </div>
                            <p className='quiet' style={{ marginTop: '0.75rem' }}>This assumes everything could have been sold at the exchange price, without gold or waiting, and that you kept every item until the next count. When most of a difference comes from one item, it says more about that item than about keeping or selling. Everything is measured in Divine Orbs, so a change in what a Divine Orb itself buys does not show.</p>
                        </>
                    );
                }}
            </QueryView>
        </Section>
    );
};

const Crafts = ({ league, money }: { league: string; money: Money }) => {
    const [crafts] = CraftsInHindsight.use({ league });
    return (
        <Section title='What you used in crafts' note='The same materials at today’s prices.'>
            <QueryView result={crafts} empty={<Notice title='No materials recorded yet' actions={<Link to='/crafts'>Go to crafts</Link>}>Record what you use on a craft and its cost is compared here with later prices.</Notice>}>
                {rows => (
                    <>
                        <div className='table-scroll'>
                            <table className='ledger'>
                                <thead><tr><th>Craft</th><th>Started</th><th className='r'>Cost then</th><th className='r'>Would cost now</th><th className='r'>Difference</th></tr></thead>
                                <tbody>{rows.map(craft => (
                                    <tr key={craft.id}>
                                        <td>{craft.goal}</td>
                                        <td>{formatDate(craft.startedAt)}</td>
                                        <td className='r'>{money.format(craft.spentDivine)}</td>
                                        <td className='r'>{money.format(craft.nowDivine)}</td>
                                        <td className='r'>{signed(craft.nowDivine - craft.spentDivine, money)}</td>
                                    </tr>
                                ))}</tbody>
                            </table>
                        </div>
                        <p className='quiet' style={{ marginTop: '0.75rem' }}>Base items and finished items are left out, because they have no exchange price.</p>
                    </>
                )}
            </QueryView>
        </Section>
    );
};

export const HindsightPage = () => {
    const { league, money } = useMarket();
    return (
        <Page title='Hindsight' lead={`Your own decisions in ${league || 'this league'}, seen with later prices. A good decision can turn out badly and the other way round, so look for what repeats, not for single cases.`} actions={<UnitPicker />}>
            <Sales league={league} money={money} />
            <Holding league={league} money={money} />
            <Crafts league={league} money={money} />
        </Page>
    );
};
