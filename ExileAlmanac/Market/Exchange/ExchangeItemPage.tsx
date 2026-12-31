import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import { formatAmount, formatTime, plural } from '../../Ui/format';
import { Figure, Figures, Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { UnitPicker } from '../UnitPicker';
import type { Money } from '../units';
import { useMarket } from '../useMarket';
import { HourBars } from './HourBars';
import { hoursOfTrade, rateText } from './pace';
import { type ItemTrade, TradeOfItem } from './Trading/Trading';

const divineId = 'CurrencyModValues';
const shownAtFirst = 8;
const share = (part: number) => part < 0.01 ? 'under 1%' : `${Math.round(part * 100)}%`;

const Verdict = ({ item, money }: { item: ItemTrade; money: Money }) => {
    const { dearest, cheapest } = item;
    if (item.id === divineId) return <p>Every price here is worked out in Divine Orbs, so payments for a Divine Orb cannot be compared with each other.</p>;
    if (!dearest || !cheapest) return <p>There is only one payment with enough trade, so there is nothing to compare it with.</p>;
    return (
        <p>
            Sellers got the most when paid in <strong>{dearest.name}</strong>: {money.format(dearest.divineEach)} each, with {money.format(dearest.divinePerHour)} traded that way per hour.
            {' '}Buyers paid the least in <strong>{cheapest.name}</strong>: {money.format(cheapest.divineEach)} each, with {money.format(cheapest.divinePerHour)} per hour.
        </p>
    );
};

const Payments = ({ item, money }: { item: ItemTrade; money: Money }) => {
    const [all, setAll] = useState(false);
    return (
        <Section title='What it was paid with' note='Averages of everything traded in the last day.'>
            <Verdict item={item} money={money} />
            <div className='table-scroll'>
                <table className='ledger'>
                    <thead><tr><th>Payment</th><th className='r'>Average rate</th><th className='r'>Average price</th><th className='r'>Traded per hour</th><th className='r'>Share</th><th className='r'>Lowest to highest rate, latest hour</th></tr></thead>
                    <tbody>{item.payments.slice(0, all ? undefined : shownAtFirst).map(payment => (
                        <tr key={payment.id}>
                            <td><Link to={`/exchange/${encodeURIComponent(payment.id)}`}>{payment.name}</Link></td>
                            <td className='r'>{rateText(payment.rate)}</td>
                            <td className='r'>{money.format(payment.divineEach)}</td>
                            <td className='r'>{money.format(payment.divinePerHour)}</td>
                            <td className='r'>{share(payment.share)}</td>
                            <td className='r quiet'>{payment.lowestRate > 0 ? payment.lowestRate === payment.highestRate ? rateText(payment.lowestRate) : `${rateText(payment.lowestRate)} to ${rateText(payment.highestRate)}` : 'not known'}</td>
                        </tr>
                    ))}</tbody>
                </table>
            </div>
            {!all && item.payments.length > shownAtFirst && <p style={{ marginTop: '0.75rem' }}><Button text label={`Show all ${item.payments.length}`} onClick={() => setAll(true)} /></p>}
            <p className='quiet' style={{ marginTop: '0.75rem' }}>Only payments with 5% or more of the trade are compared. A single odd trade can set the lowest or highest rate. If the price moved during the day, an average can differ from what you would get now.</p>
        </Section>
    );
};

export const ExchangeItemPage = () => {
    const { itemId = '' } = useParams();
    const { source, league, prices, money } = useMarket();
    const [trade] = TradeOfItem.use({ itemId });
    const name = trade.data?.[0]?.name ?? prices.data?.find(line => line.id === itemId)?.name ?? 'Item';
    const reading = (source?.hoursLeft ?? 0) > 0;
    return (
        <Page title={name} lead={`How it traded on the currency exchange in ${league || 'this league'} during the last day.`} actions={<><Link to={`/prices/${encodeURIComponent(itemId)}`}>Price history</Link><Link to='/exchange'>Whole exchange</Link><UnitPicker /></>}>
            {reading && <p className='quiet' role='status'>Still reading: {plural(source!.hoursLeft, 'hour')} to go. The numbers settle when the whole last day is in.</p>}
            <QueryView result={trade} empty={<Notice title={reading ? 'Nothing read about this item yet' : 'Not on the exchange in the last day'} actions={<Link to='/exchange'>See what is traded</Link>}>{reading ? 'It appears here as soon as an hour with this item is read.' : `Nobody offered it in ${league || 'this league'} during the hours the almanac has read.`}</Notice>}>
                {([item]) => {
                    const last = item.day[item.day.length - 1];
                    return (
                        <>
                            {item.divinePerHour > 0 && (
                                <Figures>
                                    <Figure label='Average price' value={money.format(item.divineEach)} />
                                    <Figure label='Traded per hour' value={money.format(item.divinePerHour)} />
                                    <Figure label='On offer' value={hoursOfTrade(item.hoursOnOffer)} unit='of trade' />
                                </Figures>
                            )}
                            <Section title='How easily it sells' note={`${plural(item.day.length, 'finished hour')}, until ${formatTime(last.endedAt)}.`}>
                                <p>{item.countPerHour === 0
                                    ? `Nobody bought one. At most ${formatAmount(item.onOffer)} were on offer in the latest hour.`
                                    : `About ${formatAmount(item.countPerHour)} were sold per hour. At most ${formatAmount(item.onOffer)} were on offer in the latest hour, which is ${hoursOfTrade(item.hoursOnOffer)} of trade.`}</p>
                                <p className='quiet'>The more hours are on offer, the longer a new offer at the same price can wait. Some of what is on offer may ask more than anyone pays.</p>
                            </Section>
                            {item.payments.length > 0 && <Payments item={item} money={money} />}
                            {item.divinePerHour > 0 && item.day.length > 1 && <Section title='Hour by hour' note='In your local time. This is one day, so it is not proof of a pattern.'><HourBars hours={item.day} format={money.format} /></Section>}
                        </>
                    );
                }}
            </QueryView>
        </Page>
    );
};
