import { Link } from 'react-router-dom';
import { UnitPicker } from '../../Market/UnitPicker';
import { useMarket } from '../../Market/useMarket';
import { formatDate } from '../../Ui/format';
import { Page, Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { useNow } from '../../Ui/useNow';
import { WorthInLeague } from '../Worth/Listing/Listing';
import { Goal } from './Goal';
import { ClosedInLeague } from './Listing/Listing';
import { SavingState } from './Listing/SavingState';
import { ProgressInLeague } from './Measuring/Measuring';
import { StartForm } from './StartForm';
import { goalName } from './savingText';
import './savings.css';

export const SavingsPage = () => {
    const { league, prices, money } = useMarket();
    const [underway] = ProgressInLeague.use({ league });
    const [closed] = ClosedInLeague.use({ league });
    const [worth] = WorthInLeague.use({ league });
    const now = useNow();

    if (!prices.isPerforming && !prices.hasExceptions && (prices.data?.length ?? 0) === 0) {
        return <Page title='Saving up'><Notice title='Prices come first' actions={<Link to='/prices'>Go to prices</Link>}>Goals are valued with the prices the almanac follows, and it has none yet.</Notice></Page>;
    }
    return (
        <Page title='Saving up' lead='How far you are, roughly how long is left at your own pace, and why you are not there yet.' actions={<UnitPicker />}>
            <Section title='Underway' note='Saved means your last count at today’s prices. Old items counted for the first time look like gains, and what you spend slows the pace. The log does not name a league, so all play counts.'>
                <QueryView result={underway} empty={<Notice title='Nothing to save for yet'>Name something below. Then count your vault now and then, with some play in between, to see your pace.</Notice>}>
                    {goals => (
                        <>
                            {goals.length > 1 && <p className='quiet'>Each goal looks at the same vault, so buying one sets the others back.</p>}
                            <ul className='plain-list'>{goals.map(progress => <Goal key={String(progress.id)} progress={progress} money={money} now={now} />)}</ul>
                        </>
                    )}
                </QueryView>
            </Section>
            <Section title='Save for something' note='To change a target, give the goal up and start again.'>
                <StartForm league={league} prices={prices.data ?? []} held={worth.data?.[0]?.items ?? []} money={money} />
            </Section>
            {closed.data?.length > 0 && (
                <Section title='Before'>
                    <div className='table-scroll'>
                        <table className='ledger'>
                            <thead><tr><th>Goal</th><th>What became of it</th><th className='r'>Price at the start</th><th className='r'>Paid</th></tr></thead>
                            <tbody>{closed.data.map(goal => (
                                <tr key={String(goal.id)}>
                                    <td>{goalName(goal)}</td>
                                    <td>{goal.state === SavingState.finished ? 'Bought' : 'Given up'} {goal.closedAt && formatDate(goal.closedAt)}</td>
                                    <td className='r'>{money.format(goal.count * goal.divineEach)}</td>
                                    <td className='r'>{goal.paidDivine != null ? money.format(goal.paidDivine) : goal.state === SavingState.finished ? 'Not said' : ''}</td>
                                </tr>
                            ))}</tbody>
                        </table>
                    </div>
                </Section>
            )}
        </Page>
    );
};
