import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { failure } from '../../Ui/failure';
import { formatDateTime, plural } from '../../Ui/format';
import { Section } from '../../Ui/Page';
import { Notice, QueryView } from '../../Ui/QueryView';
import { useNow } from '../../Ui/useNow';
import { AllRuns, type MapRun } from '../Runs/Listing/Listing';
import { CorrectWaystoneRun } from './Correcting/Correcting';
import { WaystonesOpened, type WaystoneUse } from './Opened/Opened';
import { WaystoneFate } from './Opened/WaystoneFate';
import { TakeBackWaystone } from './TakingBack/TakingBack';

const step = 5;
const choices = 30;

const fateOf = (use: WaystoneUse, now: number) => {
    if (use.fate === WaystoneFate.matched) return `Opened ${use.mapName}${use.picked ? ', as you said' : ''}`;
    if (use.fate === WaystoneFate.notUsed) return 'Not used: another waystone counts for that map';
    if (use.fate === WaystoneFate.waiting && now <= new Date(use.latestStart).getTime()) return 'Waiting for your next map';
    return use.picked ? 'The map you picked is no longer in the log' : 'No new map within 15 minutes. Pick one if it did open a map.';
};

const Opened = ({ use, runs, now }: { use: WaystoneUse; runs: MapRun[]; now: number }) => {
    const [picking, setPicking] = useState(false);
    const [run, setRun] = useState('');
    const [message, setMessage] = useState('');
    const [correct] = CorrectWaystoneRun.use();
    const [takeBack] = TakeBackWaystone.use();
    const distance = (other: MapRun) => Math.abs(new Date(other.startedAt).getTime() - new Date(use.openedAt).getTime());
    const nearest = picking ? [...runs].sort((one, other) => distance(one) - distance(other)).slice(0, choices).sort((one, other) => new Date(other.startedAt).getTime() - new Date(one.startedAt).getTime()) : [];
    const about = `${use.name} from ${formatDateTime(use.openedAt)}`;
    const submit = async (event: React.FormEvent) => {
        event.preventDefault();
        const result = await Object.assign(correct, { waystoneId: use.id, runId: run }).execute();
        setMessage(failure(result));
        if (result.isSuccess) setPicking(false);
    };
    return (
        <li>
            <div className='opened-head'>
                <div>
                    <strong>{use.name}</strong> <span className='quiet'>{formatDateTime(use.openedAt)}</span>
                    <p>{fateOf(use, now)}</p>
                </div>
                <div className='page-actions'>
                    {runs.length > 0 && <Button text size='small' label={use.fate === WaystoneFate.matched ? 'Change map' : 'Pick a map'} aria-label={`Pick the map for ${about}`} aria-expanded={picking} onClick={() => { setRun(use.runId); setPicking(!picking); }} />}
                    <Button text size='small' label='I never opened it' aria-label={`I never opened ${about}`} onClick={() => void Object.assign(takeBack, { waystoneId: use.id }).execute().then(result => setMessage(failure(result)))} />
                </div>
            </div>
            {use.unidentified
                ? <p className='quiet'>Not identified, so it is left out of the comparison.</p>
                : <details><summary>{plural(use.modifiers.length, 'modifier')}</summary><ul>{use.modifiers.map((line, index) => <li key={index}>{line}</li>)}</ul></details>}
            {picking && (
                <form className='bar' onSubmit={event => void submit(event)}>
                    <div className='field'>
                        <label htmlFor={`run-${String(use.id)}`}>The map it opened</label>
                        <select id={`run-${String(use.id)}`} className='plain' value={run} onChange={event => setRun(event.target.value)}>
                            <option value=''>Choose a map</option>
                            {nearest.map(other => <option key={other.id} value={other.id}>{other.areaName}, {formatDateTime(other.startedAt)}</option>)}
                        </select>
                    </div>
                    <Button type='submit' label='Save' disabled={!run} />
                </form>
            )}
            {message && <p role='alert' className='bad'>{message}</p>}
        </li>
    );
};

/** The waystones the player said they opened, and the map each one became. */
export const OpenedSection = () => {
    const [uses] = WaystonesOpened.use();
    const [runs] = AllRuns.use();
    const [shown, setShown] = useState(step);
    const now = useNow();
    return (
        <Section title='Waystones you opened' note='Each belongs to the first new map in the game log within 15 minutes. That is a guess from the times, and you can correct it.'>
            <QueryView result={uses} empty={<Notice title='None yet'>Paste a waystone above and choose I am opening this one, then open it in the game.</Notice>}>
                {all => (
                    <>
                        <ul className='plain-list opened-stones'>{all.slice(0, shown).map(use => <Opened key={String(use.id)} use={use} runs={runs.data ?? []} now={now} />)}</ul>
                        {all.length > shown && <Button outlined label={`Show ${Math.min(step, all.length - shown)} more`} onClick={() => setShown(shown + step)} />}
                    </>
                )}
            </QueryView>
        </Section>
    );
};
