import { useDeferredValue, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { formatPercent, formatTime, formatWhole, plural } from '../Ui/format';
import { Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { Spark } from '../Ui/Spark';
import { categoryLabel, isUnique } from './categories';
import { ChooseLeague } from './Leagues/Leagues';
import type { PriceLine } from './Prices/Listing/Listing';
import { UnitPicker } from './UnitPicker';
import type { Money } from './units';
import { useMarket } from './useMarket';
import { WatchList } from './Watches/WatchList';

type Order = 'divine' | 'dayChange' | 'weekChange' | 'volume' | 'name';
const shownAtFirst = 60;

/** Moves on thin trade are mostly noise, so only items that really trade count as movers. */
const movers = (lines: PriceLine[]) => {
    const traded = lines.filter(line => !isUnique(line.category) && line.volume >= 20);
    const byChange = [...traded].sort((a, b) => b.dayChange - a.dayChange);
    return { up: byChange.filter(line => line.dayChange >= 0.03).slice(0, 6), down: byChange.reverse().filter(line => line.dayChange <= -0.03).slice(0, 6) };
};

const MoverList = ({ title, lines, money }: { title: string; lines: PriceLine[]; money: Money }) => (
    <Section title={title}>
        {lines.length === 0 ? <p className='quiet'>Nothing moved more than 3% since yesterday.</p> : (
            <table className='ledger'><tbody>{lines.map(line => (
                <tr key={line.id}>
                    <td><Link to={`/prices/${encodeURIComponent(line.id)}`}>{line.name}</Link></td>
                    <td><Spark values={line.week} /></td>
                    <td className='r'>{money.format(line.divine)}</td>
                    <td className={`r ${line.dayChange > 0 ? 'good' : 'bad'}`}>{formatPercent(line.dayChange)}</td>
                </tr>
            ))}</tbody></table>
        )}
    </Section>
);

const Board = ({ lines, money }: { lines: PriceLine[]; money: Money }) => {
    const [search, setSearch] = useState('');
    const [category, setCategory] = useState('Currency');
    const [order, setOrder] = useState<Order>('divine');
    const [all, setAll] = useState(false);
    const wanted = useDeferredValue(search.trim().toLowerCase());
    const categories = useMemo(() => [...new Set(lines.map(line => line.category))].sort((a, b) => Number(isUnique(a)) - Number(isUnique(b)) || categoryLabel(a).localeCompare(categoryLabel(b))), [lines]);
    const rows = useMemo(() => lines
        .filter(line => wanted ? `${line.name} ${line.base}`.toLowerCase().includes(wanted) : category === '' || line.category === category)
        .sort((a, b) => order === 'name' ? a.name.localeCompare(b.name) : b[order] - a[order]), [lines, wanted, category, order]);
    const header = (id: Order, label: string, right = true) => (
        <th className={right ? 'r' : undefined} aria-sort={order === id ? (id === 'name' ? 'ascending' : 'descending') : undefined}>
            <button type='button' className='sort' onClick={() => setOrder(id)}>{label}{order === id && (id === 'name' ? ' ↑' : ' ↓')}</button>
        </th>
    );
    return (
        <Section title='Price board' note={wanted ? `${plural(rows.length, 'match', 'matches')} in every category` : plural(rows.length, 'item')}>
            <div className='bar'>
                <div className='field' style={{ flex: '1 1 14rem', maxWidth: '26rem' }}><label htmlFor='price-search'>Find an item</label><input id='price-search' type='search' className='plain' value={search} onChange={event => setSearch(event.target.value)} /></div>
                <div className='field'><label htmlFor='price-category'>Category</label>
                    <select id='price-category' className='plain' value={category} disabled={wanted !== ''} onChange={event => setCategory(event.target.value)}>
                        <option value=''>Everything</option>{categories.map(name => <option key={name} value={name}>{categoryLabel(name)}</option>)}
                    </select></div>
            </div>
            <div className='table-scroll'>
                <table className='ledger'>
                    <thead><tr>{header('name', 'Item', false)}{header('divine', 'Price')}{header('dayChange', 'Day')}{header('weekChange', 'Week')}<th>Past week</th>{header('volume', isUnique(rows[0]?.category ?? '') ? 'Listings' : 'Traded per hour')}</tr></thead>
                    <tbody>
                        {rows.slice(0, all ? undefined : shownAtFirst).map(line => (
                            <tr key={`${line.category}:${line.id}`}>
                                <td><Link to={`/prices/${encodeURIComponent(line.id)}`}>{line.name}</Link>{line.base && <span className='quiet'> {line.base}</span>}{(wanted || !category) && <span className='quiet'>, {categoryLabel(line.category)}</span>}</td>
                                <td className='r'>{money.format(line.divine)}</td>
                                <td className={`r ${line.dayChange > 0.001 ? 'good' : line.dayChange < -0.001 ? 'bad' : 'quiet'}`}>{formatPercent(line.dayChange)}</td>
                                <td className={`r ${line.weekChange > 0.001 ? 'good' : line.weekChange < -0.001 ? 'bad' : 'quiet'}`}>{formatPercent(line.weekChange)}</td>
                                <td><Spark values={line.week} /></td>
                                <td className='r quiet'>{isUnique(line.category) ? formatWhole(line.volume) : money.format(line.volume)}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            {!all && rows.length > shownAtFirst && <p style={{ marginTop: '0.75rem' }}><button type='button' className='sort' style={{ textDecoration: 'underline', cursor: 'pointer', background: 'none', border: 0, color: 'var(--verdigris)', font: 'inherit' }} onClick={() => setAll(true)}>Show all {rows.length}</button></p>}
        </Section>
    );
};

export const PricesPage = () => {
    const { source, league, prices, money } = useMarket();
    const [choose] = ChooseLeague.use();
    const change = async (name: string) => {
        choose.league = name;
        await choose.execute();
    };
    return (
        <Page title='Prices' lead={<>Prices come from <a href='https://poe.ninja/poe2/economy' target='_blank' rel='noreferrer'>poe.ninja</a>, about once an hour. The almanac keeps every move of 2% or more, so its history grows with your league.{source?.checkedAt && ` Last fetched at ${formatTime(source.checkedAt)}.`}</>}
            actions={<>
                {source && source.leagues.length > 0 && <div className='field'><label htmlFor='league'>League</label><select id='league' className='plain' value={league} onChange={event => void change(event.target.value)}>{source.leagues.map(name => <option key={name}>{name}</option>)}</select></div>}
                <UnitPicker />
            </>}>
            {source && !source.reachable && <Notice failed title='poe.ninja did not answer'>The prices below are the last ones recorded. The almanac tries again every five minutes.</Notice>}
            <WatchList money={money} />
            <QueryView result={prices} empty={<Notice title='Collecting the first prices'>This takes about a minute the first time.</Notice>}>
                {lines => {
                    const { up, down } = movers(lines);
                    return (
                        <>
                            <div className='columns'><MoverList title='Rising since yesterday' lines={up} money={money} /><MoverList title='Falling since yesterday' lines={down} money={money} /></div>
                            <Board lines={lines} money={money} />
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
