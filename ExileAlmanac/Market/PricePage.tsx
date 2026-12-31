import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { formatAmount, formatPercent, formatWhole } from '../Ui/format';
import { Figure, Figures, Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { TimeChart } from '../Ui/TimeChart';
import { categoryLabel, isUnique } from './categories';
import { HistoryOfItem, type PriceHistory } from './Prices/Listing/Listing';
import { UnitPicker } from './UnitPicker';
import type { Money, Unit } from './units';
import { useMarket } from './useMarket';
import { PriceDirection } from './Watches/PriceDirection';
import { SetPriceWatch } from './Watches/Setting/Setting';
import { WatchList } from './Watches/WatchList';

type RealUnit = Exclude<Unit, 'auto'>;
const units: [RealUnit, string][] = [['divine', 'Divine Orbs'], ['exalted', 'Exalted Orbs'], ['chaos', 'Chaos Orbs']];

const WatchForm = ({ item, league, money }: { item: PriceHistory; league: string; money: Money }) => {
    const startUnit: RealUnit = item.divine >= 1 ? 'divine' : 'exalted';
    const [direction, setDirection] = useState(PriceDirection.atMost);
    const [unit, setUnit] = useState<RealUnit>(startUnit);
    const [amount, setAmount] = useState('');
    const [message, setMessage] = useState('');
    const [command] = SetPriceWatch.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        Object.assign(command, { watchId: Guid.create(), league, itemId: item.id, itemName: item.name, direction, divine: money.toDivine(Number(amount), unit) });
        const result = await command.execute();
        setMessage(result.isSuccess ? '' : result.validationResults[0]?.message ?? 'The watch could not be saved. Try again.');
        if (result.isSuccess) setAmount('');
    };
    return (
        <form className='bar' onSubmit={event => void submit(event)}>
            <div className='field'><label htmlFor='watch-direction'>Tell me when it costs</label><select id='watch-direction' className='plain' value={direction} onChange={event => setDirection(Number(event.target.value))}><option value={PriceDirection.atMost}>at most</option><option value={PriceDirection.atLeast}>at least</option></select></div>
            <div className='field'><label htmlFor='watch-amount'>Price</label><input id='watch-amount' className='plain' type='number' min='0' step='any' required value={amount} placeholder={formatAmount(money.inUnit(item.divine, startUnit))} onChange={event => setAmount(event.target.value)} style={{ width: '9rem' }} /></div>
            <div className='field'><label htmlFor='watch-unit'>Currency</label><select id='watch-unit' className='plain' value={unit} onChange={event => setUnit(event.target.value as RealUnit)}>{units.map(([id, label]) => <option key={id} value={id}>{label}</option>)}</select></div>
            <Button type='submit' label='Watch this price' />
            {message && <p role='alert' className='bad'>{message}</p>}
        </form>
    );
};

const Convert = ({ item, money }: { item: PriceHistory; money: Money }) => {
    const [count, setCount] = useState('10');
    const total = Number(count) * item.divine;
    return (
        <div className='bar'>
            <div className='field'><label htmlFor='convert-count'>How many</label><input id='convert-count' className='plain' type='number' min='0' value={count} onChange={event => setCount(event.target.value)} style={{ width: '8rem' }} /></div>
            <p style={{ paddingBottom: '0.45rem' }}>{units.map(([id, label]) => `${formatAmount(money.inUnit(total, id))} ${label}`).join(', or ')}</p>
        </div>
    );
};

export const PricePage = () => {
    const { itemId = '' } = useParams();
    const { league, prices, money } = useMarket();
    const [history] = HistoryOfItem.use({ league, itemId });
    const item = history.data?.[0];
    const line = prices.data?.find(candidate => candidate.id === itemId);
    return (
        <Page title={item?.name ?? 'Price'} lead={item && [item.base, categoryLabel(item.category), league].filter(Boolean).join(', ')} actions={<><Link to='/prices'>All prices</Link><UnitPicker /></>}>
            <QueryView result={history} empty={<Notice title='No price for this item' actions={<Link to='/prices'>See all prices</Link>}>poe.ninja has not listed it in {league || 'this league'} since the almanac started following prices.</Notice>}>
                {([known]) => (
                    <>
                        <Figures>
                            <Figure label='Now' value={money.format(known.divine)} />
                            {line && <Figure label='Since yesterday' value={formatPercent(line.dayChange)} tone={line.dayChange < 0 ? 'bad' : 'good'} />}
                            {line && <Figure label='Since last week' value={formatPercent(line.weekChange)} tone={line.weekChange < 0 ? 'bad' : 'good'} />}
                            <Figure label={isUnique(known.category) ? 'Listings' : 'Traded per hour'} value={isUnique(known.category) ? formatWhole(known.volume) : money.format(known.volume)} />
                        </Figures>
                        <Section title='Day by day' note='The last price of each day. Days before the almanac first saw the item come from poe.ninja’s weekly line.'><TimeChart points={known.daily.map(point => ({ at: point.at, value: point.divine }))} format={money.format} label={`Daily price of ${known.name}`} /></Section>
                        {known.recent.length > 1 && <Section title='Latest moves'><TimeChart stepped height={200} points={known.recent.map(point => ({ at: point.at, value: point.divine }))} format={money.format} label={`Latest moves of ${known.name}`} /></Section>}
                        <WatchList money={money} itemId={itemId} />
                        <div className='columns'>
                            <Section title='Wait for a price'><WatchForm item={known} league={league} money={money} /></Section>
                            <Section title='What a stack is worth'><Convert item={known} money={money} /></Section>
                        </div>
                    </>
                )}
            </QueryView>
        </Page>
    );
};
