import { Link } from 'react-router-dom';
import { formatAmount, plural } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { UnitPicker } from '../UnitPicker';
import { moneyFrom, useUnit, type Money } from '../units';
import { useMarket } from '../useMarket';
import { BusiestItems } from './Busiest/Busiest';
import { FindItem } from './FindItem';
import { LoopsAboveOne } from './Looping/Looping';
import { hoursOfTrade } from './pace';

const Loops = ({ money }: { money: Money }) => {
    const [loops] = LoopsAboveOne.use();
    return (
        <Section title='Loops that ended above 1' note='Average rates of the latest finished hour.'>
            <p>Three conversions that lead back to where they started. Read these as odd corners of the market, not as profit you can collect. The rates are averages of an hour that is over, you may not find anyone to trade with at them, and the exchange charges gold for every conversion.</p>
            <QueryView result={loops} empty={<p className='quiet'>No loop with enough trade ended above 1 in the latest hour.</p>}>
                {rows => (
                    <div className='table-scroll'>
                        <table className='ledger'>
                            <thead><tr><th>Loop</th><th className='r'>1 became</th><th className='r'>Least trade in a step</th><th className='r'>Above 1</th></tr></thead>
                            <tbody>{rows.map(loop => (
                                <tr key={[loop.startId, ...loop.steps.map(step => step.id)].join('>')}>
                                    <td>1 × {loop.startName}{loop.steps.map(step => <span key={step.id}> → {formatAmount(step.amount)} × {step.name}</span>)}</td>
                                    <td className='r'>{loop.steps[loop.steps.length - 1].amount.toFixed(2)}</td>
                                    <td className='r'>{money.format(loop.thinnestDivine)}</td>
                                    <td className='r'>{loop.hoursAbove} of {plural(loop.hoursSeen, 'hour')}</td>
                                </tr>
                            ))}</tbody>
                        </table>
                    </div>
                )}
            </QueryView>
            <p className='quiet' style={{ marginTop: '0.75rem' }}>At most 12 are shown. Every step had at least 100 Divine Orbs of trade in the hour, and the loop had that in half of the hours or more; the rest are left out as too thin. A loop that stays above 1 all day usually means that something the average does not show stands in the way.</p>
        </Section>
    );
};

export const ExchangePage = () => {
    const { source, league, prices, money } = useMarket();
    const [busiest] = BusiestItems.use();
    const [unit] = useUnit();
    // Averages of the day are shown in the day's average orbs. Current rates would price an Exalted Orb at 1.1 of itself.
    const averages = (busiest.data ?? []).map(item => ({ id: item.id, divine: item.divineEach }));
    const ofTheDay = moneyFrom([...averages, ...(prices.data ?? [])], unit);
    return (
        <Page title='Exchange' lead={`The last day of finished hours on the currency exchange in ${league || 'the followed league'}.`} actions={<UnitPicker />}>
            {source && !source.reachable && <Notice failed title='The exchange history did not answer'>What is shown is what was read before. The almanac tries again every five minutes.</Notice>}
            {source && source.hoursLeft > 0 && <p className='quiet' role='status'>Still reading: {plural(source.hoursLeft, 'hour')} to go. The numbers settle when the whole last day is in.</p>}
            <Section title='Look up an item' note='What it was paid with, how fast it sells, and when.'><FindItem prices={prices.data ?? []} /></Section>
            <QueryView result={busiest} empty={<Notice title='No hours read yet' actions={<Link to='/prices'>Go to prices</Link>}>The almanac reads the last day from the exchange history when it starts. It takes about a minute.</Notice>}>
                {rows => (
                    <>
                        <Section title='Busiest items' note='By value traded per hour.'>
                            <div className='table-scroll'>
                                <table className='ledger'>
                                    <thead><tr><th>Item</th><th className='r'>Average price</th><th className='r'>Traded per hour</th><th className='r'>Trade on offer</th></tr></thead>
                                    <tbody>{rows.map(item => (
                                        <tr key={item.id}>
                                            <td><Link to={`/exchange/${encodeURIComponent(item.id)}`}>{item.name}</Link></td>
                                            <td className='r'>{ofTheDay.format(item.divineEach)}</td>
                                            <td className='r'>{ofTheDay.format(item.divinePerHour)}</td>
                                            <td className='r quiet'>{hoursOfTrade(item.hoursOnOffer)}</td>
                                        </tr>
                                    ))}</tbody>
                                </table>
                            </div>
                        </Section>
                        <Loops money={money} />
                    </>
                )}
            </QueryView>
        </Page>
    );
};
