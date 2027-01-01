import { MarksSection } from '../Journal/Markers/MarksSection';
import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { formatAmount, formatPercent } from '../Ui/format';
import { Figure, Figures, Page, Section } from '../Ui/Page';
import { Notice, QueryView } from '../Ui/QueryView';
import { TimeChart } from '../Ui/TimeChart';
import { categoryLabel } from './categories';
import { HistoryOfItem, type PriceHistory } from './Prices/Listing/Listing';
import { UnitPicker } from './UnitPicker';
import type { Money } from './units';
import { useMarket } from './useMarket';
import { WatchForm, watchUnits } from './Watches/WatchForm';
import { WatchList } from './Watches/WatchList';

const Convert = ({ item, money }: { item: PriceHistory; money: Money }) => {
    const [count, setCount] = useState('10');
    const total = Number(count) * item.divine;
    return (
        <div className='bar'>
            <div className='field'><label htmlFor='convert-count'>How many</label><input id='convert-count' className='plain' type='number' min='0' value={count} onChange={event => setCount(event.target.value)} style={{ width: '8rem' }} /></div>
            <p style={{ paddingBottom: '0.45rem' }}>{watchUnits.map(([id, label]) => `${formatAmount(money.inUnit(total, id))} ${label}`).join(', or ')}</p>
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
        <Page title={item?.name ?? 'Price'} lead={item && [categoryLabel(item.category), league].filter(Boolean).join(', ')} actions={<><Link to={`/exchange/${encodeURIComponent(itemId)}`}>How it trades</Link><Link to='/prices'>All prices</Link><UnitPicker /></>}>
            <QueryView result={history} empty={<Notice title='No price for this item' actions={<Link to='/prices'>See all prices</Link>}>Too little of it was traded in {league || 'this league'} since the almanac started following prices.</Notice>}>
                {([known]) => (
                    <>
                        <Figures>
                            <Figure label='Now' value={money.format(known.divine)} />
                            {line && <Figure label='Since yesterday' value={formatPercent(line.dayChange)} tone={line.dayChange < 0 ? 'bad' : 'good'} />}
                            {line && <Figure label='Since last week' value={formatPercent(line.weekChange)} tone={line.weekChange < 0 ? 'bad' : 'good'} />}
                            <Figure label='Traded per hour' value={money.format(known.volume)} />
                        </Figures>
                        <Section title='Day by day' note='The last price of each day.'><TimeChart points={known.daily.map(point => ({ at: point.at, value: point.divine }))} format={money.format} label={`Daily price of ${known.name}`} /></Section>
                        {known.recent.length > 1 && <Section title='Latest moves'><TimeChart stepped height={200} points={known.recent.map(point => ({ at: point.at, value: point.divine }))} format={money.format} label={`Latest moves of ${known.name}`} /></Section>}
                        <MarksSection />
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
