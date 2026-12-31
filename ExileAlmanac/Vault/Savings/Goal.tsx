import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Button } from '@cratis/components/Common';
import type { Money } from '../../Market/units';
import { failure } from '../../Ui/failure';
import { formatDate, formatDuration, formatPercent, plural } from '../../Ui/format';
import { PriceInput, type RealUnit } from '../../Ui/PriceInput';
import { FinishSaving } from './Finishing/Finishing';
import { GiveUpSaving } from './GivingUp/GivingUp';
import type { SavingProgress } from './Measuring/Measuring';
import { ago, goalName, signed, timeLeft } from './savingText';

interface GoalProps { progress: SavingProgress; money: Money; now: number }

/** Why something is still left: every line adds up to the last one. */
const WhyLeft = ({ progress, money }: Omit<GoalProps, 'now'>) => {
    const { goal, saved } = progress;
    if (!saved) return null;
    const moved = [saved.earned, saved.fromPrices, progress.targetMoved].some(value => Math.abs(value) >= 1e-6);
    if (!moved) return <p className='quiet'>{saved.left > 0 ? `${money.format(saved.left)} left. ` : ''}Nothing has changed since you started. When it does, you see here what came from items and what from prices.</p>;
    const since = saved.countedBeforeStart ? '' : ', since your first count';
    return (
        <div className='table-scroll'>
            <table className='ledger'>
                <caption className='sr-only'>What changed how much is left for {goalName(goal)}</caption>
                <tbody>
                    <tr><th scope='row'>Left when you started{saved.countedBeforeStart ? '' : ', by your first count'}</th><td className='r'>{money.format(saved.leftAtStart)}</td></tr>
                    <tr><th scope='row'>Items you gained or used{since}</th><td className='r'>{signed(money, -saved.earned)}</td></tr>
                    <tr><th scope='row'>Prices of what you hold{since}</th><td className='r'>{signed(money, -saved.fromPrices)}</td></tr>
                    {goal.itemId && <tr><th scope='row'>Price of <Link to={`/prices/${encodeURIComponent(goal.itemId)}`}>{goal.name}</Link></th><td className='r'>{signed(money, progress.targetMoved)}</td></tr>}
                </tbody>
                <tfoot><tr><th scope='row'>{saved.left > 0 ? 'Left now' : 'More than you need'}</th><td className='r'>{money.format(Math.abs(saved.left))}</td></tr></tfoot>
            </table>
        </div>
    );
};

export const Goal = ({ progress, money, now }: GoalProps) => {
    const { goal, saved, pace } = progress;
    const [buying, setBuying] = useState(false);
    const [amount, setAmount] = useState('');
    const [unit, setUnit] = useState<RealUnit>('divine');
    const [message, setMessage] = useState('');
    const [finish] = FinishSaving.use();
    const [giveUp] = GiveUpSaving.use();
    const buy = async (event: React.FormEvent) => {
        event.preventDefault();
        setMessage(failure(await Object.assign(finish, { savingId: goal.id, paidDivine: amount ? money.toDivine(Number(amount), unit) : undefined }).execute()));
    };
    const stop = async () => setMessage(failure(await Object.assign(giveUp, { savingId: goal.id }).execute()));
    const share = saved ? Math.max(0, saved.divine / progress.target) : 0;
    const perHour = pace.low == null || pace.high == null ? '' : `${money.format(pace.low)} to ${money.format(pace.high)}`;
    return (
        <li className='saving'>
            <h3>{goalName(goal)}</h3>
            <p className='quiet'>Since {formatDate(goal.startedAt)}. {goal.only.length > 0 ? `Only ${goal.only.map(item => item.name).join(', ')} count${goal.only.length === 1 ? 's' : ''}.` : 'Everything you count in Worth counts.'}</p>
            {saved ? (
                <>
                    <div className='saving-track' aria-hidden='true'><span style={{ width: `${Math.min(100, share * 100)}%` }} /></div>
                    <p><strong>{money.format(saved.divine)}</strong> of {money.format(progress.target)}, {Math.floor(share * 100)}%</p>
                    <p>{timeLeft(saved, pace)}</p>
                    {perHour && <p className='quiet'>Your pace: {perHour} per hour played, from {pace.stretches < 5 ? 'all' : 'the middle half of'} your latest {plural(pace.stretches, 'stretch', 'stretches')} between counts. A guess from your own past, without price moves.</p>}
                    <p className='quiet'>Last counted {ago(saved.countedAt, now)} ago{saved.hoursSince > 0 ? `, with ${formatDuration(saved.hoursSince * 3600)} played since` : ''}. <Link to='/worth'>Count again</Link></p>
                    <WhyLeft progress={progress} money={money} />
                </>
            ) : <p>The target is {money.format(progress.target)}. Nothing is counted yet, so there is no saying how far you are. <Link to='/worth'>Count your vault</Link></p>}
            {goal.itemId && !progress.priceMissing && progress.targetAtStart > 0 && Math.abs(progress.targetMoved) > 1e-6 && (
                <p className='quiet'>The price went from {money.format(progress.targetAtStart)} to {money.format(progress.target)} since you started ({formatPercent(progress.targetMoved / progress.targetAtStart)}).</p>
            )}
            {progress.priceMissing && <p className='quiet'>There is no price for this now, so the one from when you started is used.</p>}
            {buying ? (
                <form className='bar' onSubmit={event => void buy(event)}>
                    <PriceInput id={`paid-${String(goal.id)}`} label='What you paid, if you like' optional amount={amount} unit={unit} onAmount={setAmount} onUnit={setUnit} />
                    <Button type='submit' label='Save as bought' />
                    <Button text label='Cancel' onClick={() => setBuying(false)} />
                </form>
            ) : (
                <div className='page-actions'>
                    <Button size='small' label='Bought it' aria-label={`Bought ${goalName(goal)}`} onClick={() => setBuying(true)} />
                    <Button size='small' text label='Give up' aria-label={`Give up ${goalName(goal)}`} onClick={() => void stop()} />
                </div>
            )}
            {message && <p role='alert' className='bad'>{message}</p>}
        </li>
    );
};
