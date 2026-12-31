import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDateTime, plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import type { DropLog } from './Listing/Drop';
import { DropRunStanding } from './Maps/DropRunStanding';
import type { DropRun } from './Maps/Maps';
import { StartDropLogging } from './Starting/Starting';
import { StopDropLogging } from './Stopping/Stopping';

const Start = () => {
    const [what, setWhat] = useState('');
    const [message, setMessage] = useState('');
    const [command] = StartDropLogging.use();
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        setMessage(failure(await Object.assign(command, { what }).execute()));
    };
    return (
        <>
            <p className='drop-lead'>Decide what you will note, for example every Divine Orb and every unique. Start before you open a map, note all of it, and stop when you no longer want to. Every whole map in between counts, also the ones that gave nothing.</p>
            <form className='bar' onSubmit={event => void submit(event)}>
                <div className='field drop-wide'>
                    <label htmlFor='log-what'>What you will log in every map</label>
                    <input id='log-what' className='plain' required maxLength={200} autoComplete='off' value={what} onChange={event => setWhat(event.target.value)} />
                </div>
                <Button type='submit' label='Start logging' />
            </form>
            {message && <p role='alert' className='bad'>{message}</p>}
        </>
    );
};

const Stop = ({ log, runs }: { log: DropLog; runs: DropRun[] }) => {
    const [last, setLast] = useState('');
    const [message, setMessage] = useState('');
    const [command] = StopDropLogging.use();
    const now = log.stretches[log.stretches.length - 1];
    const since = runs.filter(run => new Date(run.startedAt) >= new Date(now.startedAt));
    const underway = since.find(run => run.standing === DropRunStanding.underway);
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        setMessage(failure(await Object.assign(command, { lastRunId: last }).execute()));
    };
    return (
        <>
            <p className='drop-lead'><strong className='drop-on'>Logging: {now.what}</strong><br />Since {formatDateTime(now.startedAt)}. {since.length === 0 ? 'The next map you open is the first that can count.' : `${plural(since.length, 'map')} opened since then.`}</p>
            <form className='bar' onSubmit={event => void submit(event)}>
                <div className='field'>
                    <label htmlFor='log-last'>Stop</label>
                    <select id='log-last' className='plain' value={last} onChange={event => setLast(event.target.value)}>
                        <option value=''>now</option>
                        {since.map(run => <option key={run.id} value={run.id}>after {run.areaName}, {formatDateTime(run.endedAt)}</option>)}
                    </select>
                </div>
                <Button type='submit' outlined label='Stop logging' />
            </form>
            {underway && !last && <p className='quiet'>If you stop now, the map you are in ({underway.areaName}) will not count, because it was not logged to the end.</p>}
            {message && <p role='alert' className='bad'>{message}</p>}
        </>
    );
};

export const LoggingSection = ({ log, runs }: { log?: DropLog; runs: DropRun[] }) => (
    <Section title={log?.on ? 'You are logging drops' : 'Log your drops'}>
        {log?.on ? <Stop log={log} runs={runs} /> : <Start />}
    </Section>
);
