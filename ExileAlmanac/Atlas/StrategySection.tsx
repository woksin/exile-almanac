import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import type { Money } from '../Market/units';
import { failure } from '../Ui/failure';
import { formatAmount, formatDate, formatDuration } from '../Ui/format';
import { Section } from '../Ui/Page';
import { EndStrategy } from './Strategies/Ending/Ending';
import type { StrategyResult } from './Strategies/Listing/Listing';
import { StartStrategy } from './Strategies/Starting/Starting';

const perHour = (amount: number, seconds: number) => seconds > 0 ? amount / (seconds / 3600) : 0;

export const StrategySection = ({ strategies, money }: { strategies: StrategyResult[]; money: Money }) => {
    const [name, setName] = useState('');
    const [plan, setPlan] = useState('');
    const [message, setMessage] = useState('');
    const [start] = StartStrategy.use();
    const [end] = EndStrategy.use();
    const running = strategies.find(strategy => strategy.running);
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(start, { strategyId: Guid.create(), name, plan }).execute();
        setMessage(failure(result));
        if (result.isSuccess) { setName(''); setPlan(''); }
    };
    const stop = async (strategy: StrategyResult) => setMessage(failure(await Object.assign(end, { strategyId: strategy.id }).execute()));
    return (
        <Section title='Strategies' note='Name what you are trying. Every map you run counts towards it until you stop or start another.'>
            {strategies.length > 0 && (
                <div className='table-scroll'><table className='ledger'>
                    <thead><tr><th>Strategy</th><th>Started</th><th className='r'>Maps</th><th className='r'>Maps per hour</th><th className='r'>Inside each</th><th className='r'>Deaths per 10 maps</th><th className='r'>Yield per map</th></tr></thead>
                    <tbody>{strategies.map(strategy => (
                        <tr key={String(strategy.id)}>
                            <td><strong>{strategy.name}</strong>{strategy.running && <span className='good'> running</span>}{strategy.plan && <p className='quiet' style={{ whiteSpace: 'pre-wrap', maxWidth: '45ch' }}>{strategy.plan}</p>}</td>
                            <td>{formatDate(strategy.startedAt)}</td>
                            <td className='r'>{strategy.runs}</td>
                            <td className='r'>{strategy.runs > 0 ? formatAmount(perHour(strategy.runs, strategy.secondsPlayed)) : ''}</td>
                            <td className='r'>{strategy.runs > 0 ? formatDuration(strategy.secondsInMaps / strategy.runs) : ''}</td>
                            <td className='r'>{strategy.runs > 0 ? formatAmount(10 * strategy.deaths / strategy.runs) : ''}</td>
                            <td className='r'>{strategy.runsWithYield > 0 ? <>{money.format(strategy.yieldDivine / strategy.runsWithYield)}{strategy.runsWithYield < strategy.runs && <span className='quiet'> ({strategy.runsWithYield} noted)</span>}</> : ''}</td>
                        </tr>
                    ))}</tbody>
                </table></div>
            )}
            {running && <p style={{ margin: '0.8rem 0' }}><Button outlined size='small' label={`Stop ${running.name}`} onClick={() => void stop(running)} /></p>}
            <form className='bar' style={{ marginTop: '1rem' }} onSubmit={event => void submit(event)}>
                <div className='field'><label htmlFor='strategy-name'>{running ? 'Switch to' : 'Strategy'}</label><input id='strategy-name' className='plain' required maxLength={80} value={name} onChange={event => setName(event.target.value)} style={{ width: '16rem' }} /></div>
                <div className='field' style={{ flex: '1 1 20rem' }}><label htmlFor='strategy-plan'>Tablets, waystones, atlas passives (optional)</label><input id='strategy-plan' className='plain' maxLength={2000} value={plan} onChange={event => setPlan(event.target.value)} /></div>
                <Button type='submit' label='Start' />
            </form>
            {message && <p role='alert' className='bad'>{message}</p>}
        </Section>
    );
};
